using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=jobs.db"));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// Adding validation
builder.Services.AddValidation();

// Adding authentication 
var jwt = builder.Configuration.GetSection("Jwt");
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
builder.Services.AddAuthentication().AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt["Issuer"],
        ValidAudience = jwt["Audience"],
        IssuerSigningKey = key
    };
    
    o.MapInboundClaims = false;
});

// Adding authorization
builder.Services.AddAuthorization();

// Adding CORS
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.Use(async (context, next) =>
{
    var timer = System.Diagnostics.Stopwatch.StartNew();
    await next(context);
    timer.Stop();
    Console.WriteLine($"{context.Request.Method} {context.Request.Path} -> {context.Response.StatusCode} in {timer.ElapsedMilliseconds} ms");
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapGet("/hello/{name}", (string name) => $"Hi, howdy, {name}!");

app.MapPost("/applications", async (JobApplication job, AppDbContext db, ClaimsPrincipal user) =>
{
    job.UserId = int.Parse(user.FindFirstValue("sub")!);
    db.JobApplications.Add(job);
    await db.SaveChangesAsync();
    return Results.Created($"/applications/{job.Id}", job);
}).RequireAuthorization();

app.MapGet("/applications", async (AppDbContext db, ClaimsPrincipal user) =>
{
    var userId = int.Parse(user.FindFirstValue("sub")!);
    return await db.JobApplications
        .Where(j => j.UserId == userId)
        .OrderByDescending(j => j.AppliedOn)
        .ToListAsync();
}).RequireAuthorization();

app.MapPost("/login", async (LoginRequest req, AppDbContext db, IPasswordHasher<User> hasher) =>
{
    var user = await db.Users.SingleOrDefaultAsync(u => u.Username == req.Username);
    if (user is null ||
        hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password) == PasswordVerificationResult.Failed)
        return Results.Unauthorized();

    var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = jwt["Issuer"],
        Audience = jwt["Audience"],
        Subject = new ClaimsIdentity([
            new Claim("sub", user.Id.ToString()),
            new Claim("name", user.Username)
        ]),
        Expires = DateTime.UtcNow.AddHours(1),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
    });

    return Results.Ok(new { token });
});

app.MapPost("/register", async (RegisterRequest req, AppDbContext db, IPasswordHasher<User> hasher) =>
{
    if (await db.Users.AnyAsync(u => u.Username == req.Username))
        return Results.Conflict(new { message = "Username already exists" });

    var user = new User { Username = req.Username };
    user.PasswordHash = hasher.HashPassword(user, req.Password);
    db.Users.Add(user);
    await db.SaveChangesAsync();

    return Results.Created($"/users/{user.Id}", new { user.Id, user.Username });
});

app.MapPost("/reset-password", async (ResetRequest req, AppDbContext db,
    IPasswordHasher<User> hasher, IConfiguration config) =>
{
    var user = await db.Users.SingleOrDefaultAsync(u => u.Username == req.Username);
    if (user is not null)
    {
        user.PasswordHash = hasher.HashPassword(user, config["Auth:DefaultPassword"]!);
        await db.SaveChangesAsync();
    }
    return Results.NoContent();
});

app.MapPost("/change-password", async (ChangePasswordRequest req, AppDbContext db,
    IPasswordHasher<User> hasher, ClaimsPrincipal principal) =>
{
    var userId = int.Parse(principal.FindFirstValue("sub")!);
    var user = await db.Users.FindAsync(userId);
    if (user is null) return Results.Unauthorized();

    if (hasher.VerifyHashedPassword(user, user.PasswordHash, req.CurrentPassword) == PasswordVerificationResult.Failed)
        return Results.BadRequest(new { message = "Current password is wrong" });

    user.PasswordHash = hasher.HashPassword(user, req.NewPassword);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

record LoginRequest(string Username, string Password);

record RegisterRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, StringLength(100, MinimumLength = 6)] string Password);

record ResetRequest([Required] string Username);

record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, StringLength(100, MinimumLength = 6)] string NewPassword);
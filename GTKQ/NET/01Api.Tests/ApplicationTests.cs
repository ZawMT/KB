using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public class ApplicationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Saving_with_a_token_returns_201_and_lists_it()
    {
        var password = Guid.NewGuid().ToString();
        var client = factory.CreateClient();

        await client.PostAsJsonAsync("/register", new { username = "tester", password });
        var login = await client.PostAsJsonAsync("/login", new { username = "tester", password });

        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var save = await client.PostAsJsonAsync("/applications",
            new { company = "Test Co", role = "Tester", appliedOn = DateTime.UtcNow });

        Assert.Equal(HttpStatusCode.Created, save.StatusCode);
        var list = await client.GetFromJsonAsync<List<JobApplication>>("/applications");
        Assert.Single(list!);
    }

    [Theory]
    [InlineData("tester2", "This is a wrong password")]   // right user, wrong password
    [InlineData("nobody", "This is a non-existing user")]         // user doesn't exist
    public async Task Login_with_bad_credentials_returns_401(string username, string password)
    {
        var pwd_generated = Guid.NewGuid().ToString();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/register", new { username = "tester2", password = pwd_generated });

        var login = await client.PostAsJsonAsync("/login", new { username, password });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Each_user_sees_only_their_own_applications()
    {
        var alice = await LoggedInClient("alice");
        var bob = await LoggedInClient("bob");

        await alice.PostAsJsonAsync("/applications", new { company = "A Co", role = "Dev", appliedOn = DateTime.UtcNow });
        await bob.PostAsJsonAsync("/applications", new { company = "B Co", role = "Dev", appliedOn = DateTime.UtcNow });

        var aliceList = await alice.GetFromJsonAsync<List<JobApplication>>("/applications");
        Assert.Single(aliceList!);
        Assert.Equal("A Co", aliceList![0].Company);
    }

    [Fact]
    public async Task Reset_sets_the_default_password()
    {
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/register", new { username = "forgetful", password = Guid.NewGuid().ToString() });
        await client.PostAsJsonAsync("/reset-password", new { username = "forgetful" });

        var defaultPassword = factory.Services.GetRequiredService<IConfiguration>()["Auth:DefaultPassword"];
        var login = await client.PostAsJsonAsync("/login", new { username = "forgetful", password = defaultPassword });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Change_password_with_wrong_current_password_returns_400()
    {
        var client = await LoggedInClient("changer");

        var res = await client.PostAsJsonAsync("/change-password",
            new { currentPassword = "not-it", newPassword = Guid.NewGuid().ToString() });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    private async Task<HttpClient> LoggedInClient(string username)
    {
        var client = factory.CreateClient();
        var password = Guid.NewGuid().ToString();
        await client.PostAsJsonAsync("/register", new { username, password });
        var login = await client.PostAsJsonAsync("/login", new { username, password });
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }
}

record TokenResponse(string Token);
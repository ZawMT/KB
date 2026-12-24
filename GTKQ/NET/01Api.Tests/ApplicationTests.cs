using System.Net;
using System.Net.Http.Json;

public class ApplicationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Saving_with_a_token_returns_201_and_lists_it()
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/login", new { username = "demo", password = "demo123" });
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var save = await client.PostAsJsonAsync("/applications",
            new { company = "Test Co", role = "Tester", appliedOn = DateTime.UtcNow });

        Assert.Equal(HttpStatusCode.Created, save.StatusCode);
        var list = await client.GetFromJsonAsync<List<JobApplication>>("/applications");
        Assert.Single(list!);
    }
}

record TokenResponse(string Token);
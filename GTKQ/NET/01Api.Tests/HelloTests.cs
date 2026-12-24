using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

public class HelloTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Hello_returns_the_name()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/hello/John");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("John", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Saving_without_a_token_returns_401()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsync("/applications", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
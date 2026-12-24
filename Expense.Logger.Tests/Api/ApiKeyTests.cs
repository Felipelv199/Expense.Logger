using System.Net;
using System.Text.Json;
using Expense.Logger.Api.Filters;

namespace Expense.Logger.Tests.Api;

public class ApiKeyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient ClientWithKey(string? key)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Remove(ApiKeyFilter.HeaderName);

        if (key is not null)
            client.DefaultRequestHeaders.Add(ApiKeyFilter.HeaderName, key);

        return client;
    }

    [Fact]
    public async Task Health_WithoutAKey_ReturnsOk()
    {
        var response = await ClientWithKey(null).GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/transactions", null)]
    [InlineData("GET", "/transactions", "wrong")]
    [InlineData("GET", "/transactions", ApiFactory.ApiKey + "x")]
    [InlineData("GET", "/transactions/1", null)]
    [InlineData("POST", "/transactions", null)]
    [InlineData("POST", "/imports/preview", null)]
    [InlineData("POST", "/imports/preview", "wrong")]
    public async Task Controllers_WithoutAValidKey_ReturnUnauthorized(string method, string path, string? key)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        // Empty bodies: the key is checked before the request is bound and validated.
        if (method == "POST")
            request.Content = path == "/transactions" ? new StringContent("", null, "application/json") : new MultipartFormDataContent();

        var response = await ClientWithKey(key).SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(401, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Unauthorized", body.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain(ApiFactory.ApiKey, body.RootElement.GetRawText());
    }

    [Fact]
    public async Task Controllers_WithTheKey_ReachTheAction()
    {
        // An empty form gets past the key check and fails validation, so no database is needed.
        var response = await ClientWithKey(ApiFactory.ApiKey).PostAsync("/imports/preview", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

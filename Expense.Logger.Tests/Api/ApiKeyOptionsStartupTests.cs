using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Expense.Logger.Tests.Api;

public class ApiKeyOptionsStartupTests
{
    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_WithoutAValidApiKey_Fails(string apiKey)
    {
        using var factory = new ApiFactory().WithWebHostBuilder(builder => builder.UseSetting("ApiKey:Value", apiKey));

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("ApiKey__Value", exception.Message);
    }

    [Fact]
    public void AppSettings_HasNoApiKey()
    {
        using var factory = new ApiFactory();
        var contentRoot = factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;

        var settings = new ConfigurationBuilder().AddJsonFile(Path.Combine(contentRoot, "appsettings.json")).Build();

        // The message leaves the value out, so a real key would not end up in the test output.
        Assert.True(string.IsNullOrEmpty(settings["ApiKey:Value"]), "appsettings.json must not contain an API key.");
    }
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Expense.Logger.Tests.Api;

public class BankIdOptionsStartupTests
{
    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    public void Startup_WithoutAValidBankId_Fails(string otpId)
    {
        using var factory = new ApiFactory().WithWebHostBuilder(builder => builder.UseSetting("BankIds:Otp", otpId));

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("BankIds__Otp", exception.Message);
    }

    [Fact]
    public void Startup_WithABankIdThatIsNotANumber_Fails()
    {
        using var factory = new ApiFactory().WithWebHostBuilder(builder => builder.UseSetting("BankIds:Otp", "not-a-number"));

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("BankIds:Otp", exception.Message);
    }

    [Fact]
    public void AppSettings_HasNoBankId()
    {
        using var factory = new ApiFactory();
        var contentRoot = factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;

        var settings = new ConfigurationBuilder().AddJsonFile(Path.Combine(contentRoot, "appsettings.json")).Build();

        Assert.True(string.IsNullOrEmpty(settings["BankIds:Otp"]), "appsettings.json must not set a default bank id.");
    }
}

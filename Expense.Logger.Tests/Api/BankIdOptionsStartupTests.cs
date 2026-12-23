using Expense.Logger.Business.Options;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Expense.Logger.Tests.Api;

public class BankIdOptionsStartupTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    public void Startup_WithoutAValidBankId_Fails(long? otpId)
    {
        using var factory = new ApiFactory().WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.PostConfigure<BankIdOptions>(options => options.Otp = otpId)));

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains(nameof(BankIdOptions.Otp), exception.Message);
    }
}

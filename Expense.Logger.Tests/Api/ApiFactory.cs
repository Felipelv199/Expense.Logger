using Expense.Logger.Business.Options;
using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Expense.Logger.Tests.Api;

/// <summary>Hosts the API with fake bank and bank account repositories; no database is used.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    static ApiFactory() =>
        // Program refuses to start without a connection string; the dummy value is never used to connect.
        Environment.SetEnvironmentVariable("ConnectionStrings__ExpenseLoggerDatabase", "server=localhost;database=unused;user=unused;password=unused");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IBanksRepository>();
            services.AddSingleton<IBanksRepository, FakeBanksRepository>();
            services.RemoveAll<IBankAccountsRepository>();
            services.AddSingleton<IBankAccountsRepository, FakeBankAccountsRepository>();
            // Overrides whatever the machine running the tests has in its user secrets.
            services.PostConfigure<BankIdOptions>(options => options.Otp = FakeBanksRepository.OtpId);
        });
}

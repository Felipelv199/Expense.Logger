using Expense.Logger.Api.Filters;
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
    public const string ApiKey = "test-api-key-0123456789-0123456789";

    static ApiFactory() =>
        // Program refuses to start without a connection string; the dummy value is never used to connect.
        Environment.SetEnvironmentVariable("ConnectionStrings__ExpenseLoggerDatabase", "server=localhost;database=unused;user=unused;password=unused");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        // These settings override whatever the machine running the tests has in its user secrets or environment.
        builder.UseSetting("ApiKey:Value", ApiKey).UseSetting("BankIds:Otp", FakeBanksRepository.OtpId.ToString()).ConfigureServices(services =>
        {
            services.RemoveAll<IBanksRepository>();
            services.AddSingleton<IBanksRepository, FakeBanksRepository>();
            services.RemoveAll<IBankAccountsRepository>();
            services.AddSingleton<IBankAccountsRepository, FakeBankAccountsRepository>();
        });

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add(ApiKeyFilter.HeaderName, ApiKey);
    }
}

using Expense.Logger.Api.Filters;
using Expense.Logger.Api.Options;
using Expense.Logger.Business.Implementations;
using Expense.Logger.Business.Interfaces;
using Expense.Logger.Business.Options;
using Expense.Logger.Data.ExpenseLoggerDB;
using Expense.Logger.Data.ExpenseLoggerDB.Implementations;
using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.PDFReader.Implementations;
using Expense.Logger.Data.PDFReader.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiKeyFilter>();
    options.Filters.Add<HttpResponseExceptionFilter>();
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
// No default: startup fails unless the API key is configured.
builder.Services.AddOptions<ApiKeyOptions>()
    .Bind(builder.Configuration.GetSection(ApiKeyOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
// No defaults: startup fails unless every bank with a parser has its id configured.
builder.Services.AddOptions<BankIdOptions>()
    .Bind(builder.Configuration.GetSection(BankIdOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<ITransactionsHandler, TransactionHandler>();
builder.Services.AddSingleton<IImportsHandler, ImportHandler>();
builder.Services.AddSingleton<IStatementParser, OtpStatementParser>();
builder.Services.AddSingleton<IStatementFileReader, PdfStatementFileReader>();

builder.Services.AddSingleton<ICatgoriesRepository, CatgoriesRepository>();
builder.Services.AddSingleton<ITransactionsRepository, TransactionsRepository>();
builder.Services.AddSingleton<IBankAccountsRepository, BankAccountsRepository>();
builder.Services.AddSingleton<IBanksRepository, BanksRepository>();

// Supplied via user secrets in development or the ConnectionStrings__ExpenseLoggerDatabase
// environment variable elsewhere; appsettings.json only holds an empty placeholder.
var connectionString = builder.Configuration.GetConnectionString("ExpenseLoggerDatabase");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'ExpenseLoggerDatabase' is not configured. "
        + "Set it with 'dotnet user-secrets' or the ConnectionStrings__ExpenseLoggerDatabase environment variable.");
}
builder.Services.AddPooledDbContextFactory<ExpenseLoggerDbContext>(options =>
    options.UseMySQL(connectionString));

var app = builder.Build();

// Applies pending migrations and exits without starting the server; used by deploy/deploy.sh.
if (args.Contains("--migrate"))
{
    var contextFactory = app.Services.GetRequiredService<IDbContextFactory<ExpenseLoggerDbContext>>();
    await using var context = await contextFactory.CreateDbContextAsync();
    await context.Database.MigrateAsync();
    return;
}

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

// Only reports that the process is up; it does not check the database. Needs no API key.
app.MapHealthChecks("/health");

app.MapDefaultControllerRoute();

app.MapFallbackToFile("/index.html");

app.Run();

// Makes the entry point visible to WebApplicationFactory in the test project.
public partial class Program;

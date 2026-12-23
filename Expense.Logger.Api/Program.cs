using Expense.Logger.Api.Filters;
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
    options.Filters.Add<HttpResponseExceptionFilter>();
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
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

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapDefaultControllerRoute();

app.MapFallbackToFile("/index.html");

app.Run();

// Makes the entry point visible to WebApplicationFactory in the test project.
public partial class Program;

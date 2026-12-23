using Expense.Logger.Business.Models.Transaction;
using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Business.Mappers;

public static class TransactionMappers
{
    public static Transactions ToDataModel(this TransactionCreate transactionCreate) =>
        new ()
        {
            Amount = transactionCreate.Amount,
            CategoryId = transactionCreate.CategoryId,
            Date = transactionCreate.Date ?? throw new NullReferenceException(),
            Description = transactionCreate.Description,
            Name = transactionCreate.Name,
            Type = (int)transactionCreate.Type,
        };

    public static Transaction ToBusinessModel(this Transactions transactionData) =>
        new ()
        {
            Id = transactionData.TransactionId,
            Name = transactionData.Name,
            Amount = transactionData.Amount,
            Date = transactionData.Date,
            Category = transactionData.Category?.ToBusinessModel(),
            BankAccount = transactionData.BankAccount?.ToBusinessModel(),
            Type = (TransactionType)transactionData.Type,
            Description = transactionData.Description
        };

    public static TransactionsFilter ToFilter(this TransactionQuery transactionQuery) =>
        new ()
        {
            Search = transactionQuery.Search,
            Type = transactionQuery.Type.HasValue ? (int?)transactionQuery.Type.Value : null,
            EndDate = transactionQuery.EndDate,
            MaxAmount = transactionQuery.MaxAmount,
            MinAmount = transactionQuery.MinAmount,
            StartDate = transactionQuery.StartDate
        };
}

using Expense.Logger.Business.Models.Exceptions;
using Expense.Logger.Business.Models.Transaction;
using Expense.Logger.Business.Validators;

namespace Expense.Logger.Tests.Validators;

public class TransactionValidatorsTests
{
    private static TransactionCreate Build(TransactionType type, decimal amount) => new()
    {
        Name = "Sample",
        Amount = amount,
        Date = new DateTime(2026, 1, 1),
        Type = type
    };

    [Theory]
    [InlineData(TransactionType.Expense, -10.50)]
    [InlineData(TransactionType.Income, 10.50)]
    [InlineData(TransactionType.Transfer, -10.50)]
    [InlineData(TransactionType.Transfer, 10.50)]
    public void ValidateTransactionCreate_AcceptsCorrectSigns(TransactionType type, decimal amount)
    {
        var exception = Record.Exception(() => TransactionValidators.ValidateTransactionCreate(Build(type, amount)));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(TransactionType.Expense, 10.50)]
    [InlineData(TransactionType.Expense, 0)]
    [InlineData(TransactionType.Income, -10.50)]
    [InlineData(TransactionType.Income, 0)]
    [InlineData(TransactionType.Transfer, 0)]
    public void ValidateTransactionCreate_RejectsWrongSignsWithAmountFieldError(TransactionType type, decimal amount)
    {
        var exception = Assert.Throws<InvalidTransactionCreateException>(
            () => TransactionValidators.ValidateTransactionCreate(Build(type, amount)));

        Assert.Equal("Amount", exception.Details.FieldName);
    }

    [Fact]
    public void ValidateTransactionCreate_RejectsFutureDate()
    {
        var transaction = Build(TransactionType.Expense, -1);
        transaction.Date = DateTime.Now.AddDays(1);

        var exception = Assert.Throws<InvalidTransactionCreateException>(
            () => TransactionValidators.ValidateTransactionCreate(transaction));

        Assert.Equal("Date", exception.Details.FieldName);
    }
}

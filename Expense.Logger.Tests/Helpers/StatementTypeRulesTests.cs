using Expense.Logger.Business.Helpers;
using Expense.Logger.Business.Models.Import;
using Expense.Logger.Business.Models.Transaction;

namespace Expense.Logger.Tests.Helpers;

public class StatementTypeRulesTests
{
    [Theory]
    [InlineData("SAMPLE CAFE - card purchase", -12.30, TransactionType.Expense)]
    [InlineData("SAMPLE EMPLOYER d.o.o. - salary", 2500, TransactionType.Income)]
    [InlineData("POS kup. REVOLUT**1234*/DUBLIN/IRL", -200, TransactionType.Transfer)]
    [InlineData("POS kup. M2P*SAMPLE CAFE/ZAGREB/HRV", -12.30, TransactionType.Expense)]
    [InlineData("Bankomat XX - SAMPLE/ZAGREB/HRV", -50, TransactionType.Transfer)]
    [InlineData("Naknada za vodenje racuna", -1, TransactionType.Expense)]
    public void Classify_AppliesTheTypeRules(string description, double amount, TransactionType expected) =>
        Assert.Equal(expected, StatementTypeRules.Classify(new StatementRow { Description = description, Amount = (decimal)amount }));
}

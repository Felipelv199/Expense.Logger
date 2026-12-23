namespace Expense.Logger.Business.Models.Exceptions;

public class BankAccountNotFound(long bankAccountId) : BusinessException($"Bank account with id {bankAccountId} not found.")
{
    public long BankAccountId { get; set; } = bankAccountId;
}

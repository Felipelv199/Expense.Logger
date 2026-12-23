namespace Expense.Logger.Business.Models.Exceptions;

/// <summary>The bank account belongs to another bank, or to none.</summary>
public class BankAccountNotInBank(long bankAccountId, long bankId)
    : BusinessException($"Bank account with id {bankAccountId} does not belong to the bank with id {bankId}.")
{
    public long BankAccountId { get; set; } = bankAccountId;

    public long BankId { get; set; } = bankId;
}

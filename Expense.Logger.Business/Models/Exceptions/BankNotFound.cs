namespace Expense.Logger.Business.Models.Exceptions;

public class BankNotFound(long bankId) : BusinessException($"Bank with id {bankId} not found.")
{
    public long BankId { get; set; } = bankId;
}

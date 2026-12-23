using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Data.ExpenseLoggerDB.Interfaces;

public interface IBankAccountsRepository
{
    Task<BankAccounts> Find(long bankAccountId);
}

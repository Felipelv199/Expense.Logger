using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Data.ExpenseLoggerDB.Interfaces;

public interface IBanksRepository
{
    Task<Banks> Find(long bankId);
}

using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.ExpenseLoggerDB.Models;
using Microsoft.EntityFrameworkCore;

namespace Expense.Logger.Data.ExpenseLoggerDB.Implementations;

public class BankAccountsRepository(IDbContextFactory<ExpenseLoggerDbContext> contextFactory) : IBankAccountsRepository
{
    public IDbContextFactory<ExpenseLoggerDbContext> _contextFactory = contextFactory;

    public async Task<BankAccounts> Find(long bankAccountId)
    {
        using var context = await _contextFactory.CreateDbContextAsync();

        return await context.BankAccounts.FindAsync(bankAccountId);
    }
}

using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.ExpenseLoggerDB.Models;
using Microsoft.EntityFrameworkCore;

namespace Expense.Logger.Data.ExpenseLoggerDB.Implementations;

public class BanksRepository(IDbContextFactory<ExpenseLoggerDbContext> contextFactory) : IBanksRepository
{
    public IDbContextFactory<ExpenseLoggerDbContext> _contextFactory = contextFactory;

    public async Task<Banks> Find(long bankId)
    {
        using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Banks.FindAsync(bankId);
    }
}

using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Tests.Support;

public class FakeBankAccountsRepository : IBankAccountsRepository
{
    public const long KnownId = 3;

    public const string KnownName = "OTP current account";

    public Task<BankAccounts> Find(long bankAccountId) =>
        Task.FromResult(bankAccountId == KnownId ? new BankAccounts { BankAccountId = KnownId, Name = KnownName } : null);
}

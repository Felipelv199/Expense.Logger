using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Tests.Support;

public class FakeBankAccountsRepository : IBankAccountsRepository
{
    public const long KnownId = 3;

    public const string KnownName = "OTP current account";

    public const long OtherBankId = 4;

    public const long NoBankId = 5;

    public Task<BankAccounts> Find(long bankAccountId) => Task.FromResult(bankAccountId switch
    {
        KnownId => new BankAccounts { BankAccountId = KnownId, Name = KnownName, BankId = FakeBanksRepository.OtpId },
        OtherBankId => new BankAccounts { BankAccountId = OtherBankId, Name = "Sample account", BankId = FakeBanksRepository.UnsupportedId },
        NoBankId => new BankAccounts { BankAccountId = NoBankId, Name = "Cash" },
        _ => null
    });
}

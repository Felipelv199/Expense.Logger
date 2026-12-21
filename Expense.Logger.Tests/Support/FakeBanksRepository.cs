using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Tests.Support;

public class FakeBanksRepository : IBanksRepository
{
    public const long OtpId = 1;

    /// <summary>A bank no parser exists for.</summary>
    public const long UnsupportedId = 2;

    public Task<Banks> Find(long bankId) => Task.FromResult(bankId switch
    {
        // Different casing than the parser's name: matching ignores case.
        OtpId => new Banks { BankId = OtpId, Name = "OTP Banka" },
        UnsupportedId => new Banks { BankId = UnsupportedId, Name = "Sample bank" },
        _ => null
    });
}

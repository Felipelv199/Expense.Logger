using Expense.Logger.Business.Implementations;
using Expense.Logger.Business.Options;
using Microsoft.Extensions.Options;

namespace Expense.Logger.Tests.Support;

public static class TestParsers
{
    public static OtpStatementParser Otp() =>
        new(Options.Create(new BankIdOptions { Otp = FakeBanksRepository.OtpId }));
}

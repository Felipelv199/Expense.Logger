using Expense.Logger.Business.Helpers;
using Expense.Logger.Business.Implementations;
using Expense.Logger.Business.Models.Exceptions;
using Expense.Logger.Data.PDFReader.Implementations;
using Expense.Logger.Data.PDFReader.Models;
using Expense.Logger.Tests.Support;

namespace Expense.Logger.Tests.Implementations;

public class OtpStatementParserTests
{
    private readonly OtpStatementParser _parser = TestParsers.Otp();

    private static IReadOnlyList<StatementWord> Read(byte[] pdf) => new PdfStatementFileReader().ReadWords(pdf);

    [Fact]
    public void Parse_SampleStatement_ReadsHeaderBalancesAndRows()
    {
        var words = Read(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows()));

        var statement = _parser.Parse(words);

        Assert.Equal(FakeBanksRepository.OtpId, _parser.BankId);
        Assert.Equal("EUR", statement.Currency);
        Assert.Equal(new DateOnly(2026, 11, 1), statement.PeriodStart);
        Assert.Equal(new DateOnly(2026, 11, 30), statement.PeriodEnd);
        Assert.Equal(1000m, statement.OpeningBalance);
        Assert.Equal(3236.70m, statement.ClosingBalance);
        Assert.Equal([2500.00m, -12.30m, -1.00m, -200.00m, -50.00m], statement.Rows.Select(r => r.Amount));
        Assert.Equal(["1201", "1202", "1203", "1204", "1205"], statement.Rows.Select(r => r.Reference));
        Assert.Equal(
            ["SAMPLE EMPLOYER d.o.o.", "SAMPLE CAFE", "Naknada za vodenje racuna", "REVOLUT", "Bankomat XX - SAMPLE"],
            statement.Rows.Select(r => r.Name));
        Assert.Equal(new DateOnly(2026, 11, 21), statement.Rows[4].Date);
        Assert.True(BalanceChecker.Check(statement).Reconciled);
    }

    [Fact]
    public void Parse_DescriptionWrappedAroundTheDateLine_StaysInOneRow()
    {
        var rows = OtpStatementPdf.SampleRows();
        var words = Read(OtpStatementPdf.Build(1000m, rows));

        var statement = _parser.Parse(words);

        // Row 1202 has three description lines with the date on the middle one.
        Assert.Equal(5, statement.Rows.Count);
        Assert.Equal("POS kup. M2P*SAMPLE CAFE/ZAGREB/HRV", statement.Rows[1].Description);
        Assert.Equal(new DateOnly(2026, 11, 5), statement.Rows[1].Date);
    }

    [Fact]
    public void Parse_TableSplitAcrossPagesWithRepeatedHeader_KeepsAllRows()
    {
        var words = Read(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows(), rowsPerPage: 2));

        var statement = _parser.Parse(words);

        Assert.Equal(5, statement.Rows.Count);
        Assert.Equal(3236.70m, statement.ClosingBalance);
        Assert.True(BalanceChecker.Check(statement).Reconciled);
    }

    [Fact]
    public void Parse_IgnoresFooterAndLegendAfterTheClosingBalance()
    {
        var words = Read(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows()));

        var statement = _parser.Parse(words);

        Assert.Equal(5, statement.Rows.Count);
        Assert.DoesNotContain(statement.Rows, r => r.Description.Contains("Legenda") || r.Description.Contains("Stranica"));
        Assert.Equal(new DateOnly(2026, 11, 30), statement.PeriodEnd);
    }

    [Fact]
    public void Parse_OutputNeverContainsIbansOrCardData()
    {
        var statement = _parser.Parse(Read(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows())));

        foreach (var row in statement.Rows)
        {
            foreach (var text in new[] { row.Name, row.Description })
            {
                Assert.DoesNotContain("HR1234567890123456789", text);
                Assert.DoesNotContain("ACode", text);
                Assert.DoesNotContain("Kart", text);
                Assert.DoesNotContain("123456******1234", text);
            }
        }
    }

    [Fact]
    public void Parse_BrokenRunningBalance_IsDetectedByTheChecker()
    {
        var rows = OtpStatementPdf.SampleRows().ToList();
        rows[1] = rows[1] with { BalanceOverride = 3478.70m };

        var statement = _parser.Parse(Read(OtpStatementPdf.Build(1000m, rows)));
        var result = BalanceChecker.Check(statement);

        Assert.False(result.Reconciled);
        Assert.Contains(1, result.RowIssues.Keys);
    }

    [Fact]
    public void CanParse_OtpStatement_IsTrue() =>
        Assert.True(_parser.CanParse(Read(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows()))));

    [Fact]
    public void CanParse_StatementOfAnotherBank_IsFalse() =>
        Assert.False(_parser.CanParse(Read(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows(), bankLine: "Another bank d.d."))));

    [Fact]
    public void CanParse_PdfWithoutTable_IsFalse() =>
        Assert.False(_parser.CanParse(Read(TestPdf.Create([new TestText("OTP banka - hello", 50, 50)]))));

    [Fact]
    public void Parse_PdfWithoutTable_IsUnsupported() =>
        Assert.Throws<UnsupportedStatementException>(() =>
            _parser.Parse(Read(TestPdf.Create([new TestText("OTP banka - hello", 50, 50)]))));
}

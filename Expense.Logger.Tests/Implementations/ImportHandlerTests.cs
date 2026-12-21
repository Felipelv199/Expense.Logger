using Expense.Logger.Business.Implementations;
using Expense.Logger.Business.Models.Exceptions;
using Expense.Logger.Business.Models.Import;
using Expense.Logger.Business.Models.Transaction;
using Expense.Logger.Data.PDFReader.Implementations;
using Expense.Logger.Tests.Support;

namespace Expense.Logger.Tests.Implementations;

public class ImportHandlerTests
{
    private readonly ImportHandler _handler = new(
        new FakeBanksRepository(), new FakeBankAccountsRepository(), new PdfStatementFileReader(), [new OtpStatementParser()]);

    private Task<StatementPreview> Preview(
        byte[] file,
        long bankAccountId = FakeBankAccountsRepository.KnownId,
        long bankId = FakeBanksRepository.OtpId) =>
        _handler.PreviewAsync(file, bankId, bankAccountId);

    [Fact]
    public async Task PreviewAsync_SampleStatement_ReturnsReconciledPreviewWithTypedRows()
    {
        var preview = await Preview(OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows(), rowsPerPage: 3));

        Assert.Equal("OTP Banka", preview.Bank);
        Assert.Equal(FakeBanksRepository.OtpId, preview.BankId);
        Assert.Equal(FakeBankAccountsRepository.KnownId, preview.BankAccountId);
        Assert.Equal("EUR", preview.Currency);
        Assert.Equal(1000m, preview.OpeningBalance);
        Assert.Equal(3236.70m, preview.ClosingBalance);
        Assert.True(preview.Reconciled);
        Assert.Equal(
            [TransactionType.Income, TransactionType.Expense, TransactionType.Expense, TransactionType.Transfer, TransactionType.Transfer],
            preview.Rows.Select(r => r.Type));
        Assert.Equal([2500.00m, -12.30m, -1.00m, -200.00m, -50.00m], preview.Rows.Select(r => r.Amount));
        Assert.All(preview.Rows, row =>
        {
            Assert.Equal(FakeBankAccountsRepository.KnownName, row.Account);
            Assert.Null(row.AccountDestiny);
            Assert.Equal("new", row.Status);
            Assert.Empty(row.Issues);
        });
    }

    [Fact]
    public async Task PreviewAsync_BrokenRunningBalance_ReturnsPreviewMarkingTheBreakingRowInvalid()
    {
        var rows = OtpStatementPdf.SampleRows().ToList();
        rows[1] = rows[1] with { BalanceOverride = 3478.70m };

        var preview = await Preview(OtpStatementPdf.Build(1000m, rows));

        Assert.False(preview.Reconciled);
        Assert.Equal(["new", "invalid", "new", "new", "new"], preview.Rows.Select(r => r.Status));
        Assert.Equal(
            "Running balance does not match: expected 3487.70, statement shows 3478.70",
            Assert.Single(preview.Rows[1].Issues));
    }

    [Fact]
    public async Task PreviewAsync_RowWithAFutureDate_IsInvalidWithTheValidatorMessage()
    {
        var future = DateTime.Today.AddDays(30).ToString("dd.MM.yyyy");
        var rows = new List<FixtureRow> { new(["1301, SAMPLE SHOP"], MoneyOut: 5m, Date: future) };

        var preview = await Preview(OtpStatementPdf.Build(100m, rows));

        var row = Assert.Single(preview.Rows);
        Assert.Equal("invalid", row.Status);
        Assert.Contains("Date cannot be in the future", row.Issues);
    }

    [Fact]
    public async Task PreviewAsync_UnknownBankAccount_ThrowsBeforeReadingTheFile()
    {
        var exception = await Assert.ThrowsAsync<BankAccountNotFound>(() => Preview("not a pdf"u8.ToArray(), bankAccountId: 99));

        Assert.Equal(99, exception.BankAccountId);
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 1, 2, 3 })]
    public async Task PreviewAsync_EmptyOrNonPdfFile_ThrowsInvalidStatementFile(byte[] file)
    {
        var exception = await Assert.ThrowsAsync<InvalidStatementFileException>(() => Preview(file));

        Assert.Equal("file", exception.Details.FieldName);
    }

    [Fact]
    public async Task PreviewAsync_UnknownBank_ThrowsBeforeReadingTheFile()
    {
        var exception = await Assert.ThrowsAsync<BankNotFound>(() => Preview("not a pdf"u8.ToArray(), bankId: 99));

        Assert.Equal(99, exception.BankId);
    }

    [Theory]
    [InlineData(FakeBankAccountsRepository.OtherBankId)]
    [InlineData(FakeBankAccountsRepository.NoBankId)]
    public async Task PreviewAsync_AccountNotInTheBank_ThrowsBankAccountNotInBank(long bankAccountId)
    {
        var exception = await Assert.ThrowsAsync<BankAccountNotInBank>(
            () => Preview("not a pdf"u8.ToArray(), bankAccountId));

        Assert.Equal(bankAccountId, exception.BankAccountId);
    }

    [Fact]
    public async Task PreviewAsync_BankWithoutAParser_NeverTriesAnotherBanksParser()
    {
        var exception = await Assert.ThrowsAsync<UnsupportedStatementException>(() => Preview(
            OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows()),
            FakeBankAccountsRepository.OtherBankId,
            FakeBanksRepository.UnsupportedId));

        Assert.Equal("Statements from bank Sample bank are not supported", exception.Details.Description);
    }

    [Fact]
    public async Task PreviewAsync_PdfFromAnotherBank_ThrowsStatementBankMismatch()
    {
        var exception = await Assert.ThrowsAsync<StatementBankMismatch>(
            () => Preview(TestPdf.Create([new TestText("Hello", 50, 50)])));

        Assert.Equal("file", exception.Details.FieldName);
    }
}

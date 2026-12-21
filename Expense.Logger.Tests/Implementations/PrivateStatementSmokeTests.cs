using Expense.Logger.Business.Implementations;
using Expense.Logger.Tests.Support;
using Expense.Logger.Data.PDFReader.Implementations;

namespace Expense.Logger.Tests.Implementations;

/// <summary>
/// Runs every PDF in tests/fixtures/private/ (git-ignored) through the preview pipeline.
/// Real statements are only used locally and never committed; the test is skipped when the folder is empty.
/// </summary>
public class PrivateStatementSmokeTests
{
    private static string[] Files()
    {
        var directory = AppContext.BaseDirectory;

        while (directory is not null && !File.Exists(Path.Combine(directory, "Expense.Logger.slnx")))
            directory = Path.GetDirectoryName(directory);

        var folder = directory is null ? null : Path.Combine(directory, "tests", "fixtures", "private");

        return folder is not null && Directory.Exists(folder) ? Directory.GetFiles(folder, "*.pdf") : [];
    }

    [SkippableFact]
    public async Task RealStatements_PreviewAndReconcile()
    {
        var files = Files();
        Skip.If(files.Length == 0, "No private fixtures in tests/fixtures/private/");

        var handler = new ImportHandler(
            new FakeBanksRepository(), new FakeBankAccountsRepository(), new PdfStatementFileReader(), [new OtpStatementParser()]);

        foreach (var file in files)
        {
            var preview = await handler.PreviewAsync(
                await File.ReadAllBytesAsync(file), FakeBanksRepository.OtpId, FakeBankAccountsRepository.KnownId);

            Assert.True(preview.Reconciled, $"{Path.GetFileName(file)} did not reconcile");
            Assert.NotEmpty(preview.Rows);
            Assert.All(preview.Rows, row => Assert.Empty(row.Issues));
        }
    }
}

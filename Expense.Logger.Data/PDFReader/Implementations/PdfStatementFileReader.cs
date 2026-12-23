using Expense.Logger.Data.PDFReader.Interfaces;
using Expense.Logger.Data.PDFReader.Models;
using UglyToad.PdfPig;

namespace Expense.Logger.Data.PDFReader.Implementations;

public class PdfStatementFileReader : IStatementFileReader
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    private const int SignatureSearchLength = 1024;

    public IReadOnlyList<StatementWord> ReadWords(byte[] content)
    {
        if (content is null || content.Length == 0)
            throw new StatementFileException("The file is empty.");

        if (!StartsLikePdf(content))
            throw new StatementFileException("The file is not a PDF.");

        try
        {
            using var document = PdfDocument.Open(content);

            if (document.IsEncrypted)
                throw new StatementFileException("Encrypted PDF files are not supported.");

            var words = new List<StatementWord>();

            foreach (var page in document.GetPages())
            {
                var height = page.Height;

                words.AddRange(page.GetWords().Select(word => new StatementWord(
                    word.Text,
                    word.BoundingBox.Left,
                    word.BoundingBox.Right,
                    height - word.BoundingBox.Top,
                    height - word.BoundingBox.Bottom,
                    page.Number)));
            }

            return words;
        }
        catch (StatementFileException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // Includes PdfPig's format and encryption exceptions; the message is kept generic on purpose
            // so nothing from the statement ends up in an error response.
            throw new StatementFileException(exception.GetType().Name.Contains("Encrypted")
                ? "Encrypted PDF files are not supported."
                : "The PDF file could not be read.");
        }
    }

    private static bool StartsLikePdf(byte[] content) =>
        content.AsSpan(0, Math.Min(content.Length, SignatureSearchLength)).IndexOf(PdfSignature) >= 0;
}

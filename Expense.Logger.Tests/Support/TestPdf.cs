using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Expense.Logger.Tests.Support;

/// <summary>A piece of text placed on a page. Coordinates are top-down, in points.</summary>
public record TestText(string Text, double X, double Top, bool RightAligned = false);

/// <summary>Builds small PDFs in memory so tests never need a real statement.</summary>
public static class TestPdf
{
    public const double PageWidth = 595;

    public const double PageHeight = 842;

    private const double FontSize = 9;

    public static byte[] Create(params IEnumerable<TestText>[] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);

        foreach (var texts in pages)
        {
            var page = builder.AddPage(PageWidth, PageHeight);

            foreach (var text in texts)
            {
                var x = text.X;

                if (text.RightAligned)
                {
                    var letters = page.MeasureText(text.Text, FontSize, new PdfPoint(0, 0), font);
                    x = text.X - (letters[^1].EndBaseLine.X - letters[0].StartBaseLine.X);
                }

                page.AddText(text.Text, FontSize, new PdfPoint(x, PageHeight - text.Top), font);
            }
        }

        return builder.Build();
    }
}

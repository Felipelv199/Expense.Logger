using Expense.Logger.Data.PDFReader.Implementations;
using Expense.Logger.Data.PDFReader.Models;
using Expense.Logger.Tests.Support;

namespace Expense.Logger.Tests.PDFReader;

public class PdfStatementFileReaderTests
{
    private readonly PdfStatementFileReader _reader = new();

    [Fact]
    public void ReadWords_ReturnsWordsWithTopDownPositions()
    {
        var pdf = TestPdf.Create(
            [new TestText("Hello", 50, 100), new TestText("World", 200, 300)],
            [new TestText("Second", 50, 100)]);

        var words = _reader.ReadWords(pdf);

        Assert.Equal(["Hello", "World", "Second"], words.Select(w => w.Text));
        var hello = words[0];
        var world = words[1];
        Assert.Equal(50, hello.Left, 1);
        Assert.True(hello.Right > hello.Left);
        Assert.True(world.Top > hello.Top, "a lower word has a larger top value");
        Assert.InRange(hello.Top, 85, 105);
        Assert.Equal([1, 1, 2], words.Select(w => w.Page));
    }

    [Fact]
    public void ReadWords_SplitsTextIntoWords()
    {
        var pdf = TestPdf.Create([new TestText("POS kup. SAMPLE CAFE", 50, 100)]);

        var words = _reader.ReadWords(pdf);

        Assert.Equal(["POS", "kup.", "SAMPLE", "CAFE"], words.Select(w => w.Text));
    }

    [Fact]
    public void ReadWords_RightAlignedTextEndsAtTheGivenEdge()
    {
        var pdf = TestPdf.Create([new TestText("1.234,56", 400, 100, RightAligned: true)]);

        var word = Assert.Single(_reader.ReadWords(pdf));

        Assert.Equal(400, word.Right, 1);
    }

    [Fact]
    public void ReadWords_RejectsEmptyFile() =>
        Assert.Throws<StatementFileException>(() => _reader.ReadWords([]));

    [Fact]
    public void ReadWords_RejectsNonPdfFile() =>
        Assert.Throws<StatementFileException>(() => _reader.ReadWords("just some text"u8.ToArray()));

    [Fact]
    public void ReadWords_RejectsCorruptPdf() =>
        Assert.Throws<StatementFileException>(() => _reader.ReadWords("%PDF-1.4\nnot really a pdf"u8.ToArray()));
}

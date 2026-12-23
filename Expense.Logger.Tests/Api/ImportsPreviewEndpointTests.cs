using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Expense.Logger.Tests.Support;

namespace Expense.Logger.Tests.Api;

public class ImportsPreviewEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static MultipartFormDataContent Form(byte[] file = null, string bankAccountId = null, string bankId = "1")
    {
        var form = new MultipartFormDataContent();

        if (file is not null)
        {
            var content = new ByteArrayContent(file);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(content, "file", "statement.pdf");
        }

        if (bankId is not null)
            form.Add(new StringContent(bankId), "bankId");

        if (bankAccountId is not null)
            form.Add(new StringContent(bankAccountId), "bankAccountId");

        return form;
    }

    private static byte[] SamplePdf() => OtpStatementPdf.Build(1000m, OtpStatementPdf.SampleRows(), rowsPerPage: 3);

    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(MultipartFormDataContent form)
    {
        var response = await _client.PostAsync("/imports/preview", form);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return (response.StatusCode, document.RootElement.Clone());
    }

    [Fact]
    public async Task Preview_ValidStatement_ReturnsTheDocumentedShape()
    {
        var (status, body) = await Post(Form(SamplePdf(), "3"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("OTP Banka", body.GetProperty("bank").GetString());
        Assert.Equal(1, body.GetProperty("bankId").GetInt64());
        Assert.Equal(3, body.GetProperty("bankAccountId").GetInt64());
        Assert.Equal("EUR", body.GetProperty("currency").GetString());
        Assert.Equal("2026-11-01", body.GetProperty("periodStart").GetString());
        Assert.Equal("2026-11-30", body.GetProperty("periodEnd").GetString());
        Assert.Equal(3236.70m, body.GetProperty("closingBalance").GetDecimal());
        Assert.True(body.GetProperty("reconciled").GetBoolean());

        var rows = body.GetProperty("rows");
        Assert.Equal(5, rows.GetArrayLength());

        var first = rows[0];
        Assert.Equal("2026-11-03", first.GetProperty("date").GetString());
        Assert.Equal(2500.00m, first.GetProperty("amount").GetDecimal());
        Assert.Equal("Income", first.GetProperty("type").GetString());
        Assert.Equal("1201", first.GetProperty("reference").GetString());
        Assert.Equal("OTP current account", first.GetProperty("account").GetString());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("accountDestiny").ValueKind);
        Assert.Equal("new", first.GetProperty("status").GetString());
        Assert.Equal(0, first.GetProperty("issues").GetArrayLength());
        Assert.Equal("Transfer", rows[3].GetProperty("type").GetString());
    }

    [Fact]
    public async Task Preview_ResponseNeverContainsIbansOrCardData()
    {
        var response = await _client.PostAsync("/imports/preview", Form(SamplePdf(), "3"));
        var text = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("HR1234567890123456789", text);
        Assert.DoesNotContain("ACode", text);
        Assert.DoesNotContain("123456******1234", text);
    }

    [Fact]
    public async Task Preview_MissingFile_Returns400()
    {
        var (status, _) = await Post(Form(file: null, bankAccountId: "3"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Preview_MissingBankAccountId_Returns400()
    {
        var (status, _) = await Post(Form(SamplePdf()));

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Preview_UnknownBankAccountId_Returns400WithErrorResponse()
    {
        var (status, body) = await Post(Form(SamplePdf(), "99"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Contains("99", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Preview_MissingBankId_Returns400()
    {
        var (status, _) = await Post(Form(SamplePdf(), "3", bankId: null));

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Preview_UnknownBankId_Returns400WithErrorResponse()
    {
        var (status, body) = await Post(Form(SamplePdf(), "3", bankId: "99"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal("Bank with id 99 not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Preview_AccountFromAnotherBank_Returns400WithErrorResponse()
    {
        var (status, body) = await Post(Form(SamplePdf(), "4"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal("Bank account with id 4 does not belong to the bank with id 1.", body.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData(new byte[0], "file")]
    [InlineData(new byte[] { 1, 2, 3, 4 }, "file")]
    public async Task Preview_EmptyOrNonPdf_Returns400WithFileError(byte[] file, string field)
    {
        var (status, body) = await Post(Form(file, "3"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal(field, body.GetProperty("errors")[0].GetProperty("field").GetString());
    }

    [Fact]
    public async Task Preview_PdfFromAnUnsupportedBank_Returns400WithFileError()
    {
        var pdf = TestPdf.Create([new TestText("Hello", 50, 50)]);

        var (status, body) = await Post(Form(pdf, "3"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal("file", body.GetProperty("errors")[0].GetProperty("field").GetString());
    }
}

using Expense.Logger.Api.Models;
using Expense.Logger.Business.Interfaces;
using Expense.Logger.Business.Models.Import;
using Microsoft.AspNetCore.Mvc;

namespace Expense.Logger.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ImportsController(IImportsHandler importsHandler) : ControllerBase()
{
    // The statement is processed in memory only; nothing is written to disk or the database.
    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [Produces(typeof(StatementPreview))]
    public async Task<ActionResult> Preview([FromForm] ImportPreviewRequest request)
    {
        using var memory = new MemoryStream();
        await request.File.CopyToAsync(memory);

        return Ok(await importsHandler.PreviewAsync(memory.ToArray(), request.BankId!.Value, request.BankAccountId!.Value));
    }
}

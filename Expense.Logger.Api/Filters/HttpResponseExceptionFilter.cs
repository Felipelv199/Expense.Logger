using Expense.Logger.Api.Mappers;
using Expense.Logger.Api.Models;
using Expense.Logger.Business.Models.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net;
using InvalidDataException = Expense.Logger.Business.Models.Exceptions.InvalidDataException;

namespace Expense.Logger.Api.Filters;

public class HttpResponseExceptionFilter : IActionFilter, IOrderedFilter
{
    public int Order => int.MaxValue - 10;

    public void OnActionExecuting(ActionExecutingContext context) { }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception == null)
        {
            return;
        }

        var errorResponse = BuildErrorResponse(context.Exception);

        // The HTTP status must match the body, otherwise clients get a 200 carrying an error.
        context.Result = new ObjectResult(errorResponse) { StatusCode = errorResponse.Status };
        context.ExceptionHandled = true;
    }

    private static ErrorResponse BuildErrorResponse(Exception exception)
    {
        var httpStatus = GetHttpStatus(exception);

        return new()
        {
            Status = (int)httpStatus,
            Code = httpStatus.ToString(),
            Message = GetErrorMessage(exception),
            RequestId = Guid.NewGuid().ToString(),
            Errors = httpStatus == HttpStatusCode.BadRequest ? GetErrorDetails(exception) : []
        };
    }

    private static HttpStatusCode GetHttpStatus(Exception exception) => exception switch
    {
        TransactionNotFound => HttpStatusCode.NotFound,

        TransactionCategoryNotFound or BankAccountNotFound or InvalidTransactionCreateException or InvalidTransactionQueryException
            or InvalidStatementFileException or UnsupportedStatementException
            or BankNotFound or BankAccountNotInBank or StatementBankMismatch => HttpStatusCode.BadRequest,

        _ => HttpStatusCode.InternalServerError,
    };

    private static string GetErrorMessage(Exception exception) => exception switch
    {
        TransactionNotFound transactionNotFound => transactionNotFound.Message,

        TransactionCategoryNotFound transactionCategoryNotFound => transactionCategoryNotFound.Message,

        BankAccountNotFound bankAccountNotFound => bankAccountNotFound.Message,

        BankNotFound bankNotFound => bankNotFound.Message,

        BankAccountNotInBank bankAccountNotInBank => bankAccountNotInBank.Message,

        InvalidDataException invalidDataException => invalidDataException.Message,

        _ => "The server was unable to complete your request. Please try again later."
    };

    private static IEnumerable<ErrorDetails> GetErrorDetails(Exception exception) => exception is
        InvalidDataException invalidDataException ? [invalidDataException.Details.ToErrorDetails()] : [];
}

using Expense.Logger.Api.Models;
using Expense.Logger.Api.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Expense.Logger.Api.Filters;

/// <summary>
/// Rejects controller requests without the configured API key. As an authorization filter it runs before
/// model binding. Endpoints mapped outside MVC, such as /health, are not covered.
/// </summary>
public class ApiKeyFilter(IOptions<ApiKeyOptions> options) : IAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    private readonly byte[] _apiKey = Encoding.UTF8.GetBytes(options.Value.Value);

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var providedKey = Encoding.UTF8.GetBytes(context.HttpContext.Request.Headers[HeaderName].ToString());

        // Constant-time comparison, so response times do not reveal how much of the key matched.
        if (CryptographicOperations.FixedTimeEquals(providedKey, _apiKey))
        {
            return;
        }

        // HttpResponseExceptionFilter does not handle authorization filters, so the result is set here.
        var errorResponse = new ErrorResponse
        {
            Status = (int)HttpStatusCode.Unauthorized,
            Code = HttpStatusCode.Unauthorized.ToString(),
            Message = $"A valid API key is required in the {HeaderName} header.",
            RequestId = Guid.NewGuid().ToString()
        };
        context.Result = new ObjectResult(errorResponse) { StatusCode = errorResponse.Status };
    }
}

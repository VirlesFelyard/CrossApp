using Core;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Errors;

public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false;

        await Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Конфлікт доменних правил.",
            detail: domainException.Message).ExecuteAsync(httpContext);

        return true;
    }
}

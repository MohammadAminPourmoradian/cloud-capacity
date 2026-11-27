using CloudCapacity.OrderManagement.Core.Service.Model;
using Microsoft.AspNetCore.WebUtilities;

namespace CloudCapacity.OrderManagement.Api.Results;

public readonly record struct ApiResult<T>(T Data);

public static class ApiResult
{
    public static ServiceError ErrorFromStatusCode(int statusCode) => statusCode switch
    {
        500 => new("INTERNAL_ERROR", "An unexpected error occurred."),
        _ => new($"HTTP_{statusCode}", ReasonPhrases.GetReasonPhrase(statusCode))
    };

    public static object ErrorBody(ServiceError error) => new { Error = error };

    public static Task WriteErrorAsync(HttpContext context, int statusCode, ServiceError error,
        CancellationToken cancellationToken)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(ErrorBody(error), cancellationToken);
    }

    public static Task WriteStatusErrorAsync(HttpContext context)
    {
        var status = context.Response.StatusCode;
        return WriteErrorAsync(context, status, ErrorFromStatusCode(status), context.RequestAborted);
    }
}

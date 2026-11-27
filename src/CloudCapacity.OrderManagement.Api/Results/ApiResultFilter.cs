using CloudCapacity.OrderManagement.Core.Service.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CloudCapacity.OrderManagement.Api.Results;

public sealed class ApiResultFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ObjectResult result)
            return;

        var status = result.StatusCode ?? context.HttpContext.Response.StatusCode;
        if (status >= 400)
        {
            var error = result.Value switch
            {
                ServiceError serviceError => serviceError,
                ValidationProblemDetails validation => new ServiceError("INVALID_MODEL",
                    "One or more fields are invalid.", validation.Errors),
                _ => ApiResult.ErrorFromStatusCode(status)
            };
            context.Result = new JsonResult(ApiResult.ErrorBody(error)) { StatusCode = status };
        }
        else if (status is >= 200 and < 300)
        {
            context.Result = new JsonResult(new ApiResult<object?>(result.Value)) { StatusCode = status };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}

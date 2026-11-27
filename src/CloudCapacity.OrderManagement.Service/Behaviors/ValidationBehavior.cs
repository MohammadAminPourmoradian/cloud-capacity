using CloudCapacity.OrderManagement.Core.Service.Model;
using FluentValidation;
using MediatR;

namespace CloudCapacity.OrderManagement.Service.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : ServiceResponse, new()
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            if (result.Errors.FirstOrDefault() is { } failure)
                return new TResponse { Error = new ServiceError(failure.ErrorCode, failure.ErrorMessage) };
        }

        return await next();
    }
}

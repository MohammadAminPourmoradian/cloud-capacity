using CloudCapacity.OrderManagement.Core.DependencyInjection;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using FluentValidation;

namespace CloudCapacity.OrderManagement.Service.AbstractValidator;

public abstract class CustomerOrderValidator<TRequest> : AbstractValidator<TRequest>, ITransientLifetime
    where TRequest : ICustomerOrderRequest
{
    protected CustomerOrderValidator()
    {
        RuleFor(request => request.CustomerId)
            .Must(id => id is { Length: > 0 and <= 64 } &&
                id.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_'))
            .WithErrorCode("INVALID_CUSTOMER_ID")
            .WithMessage("Invalid customer ID.");
    }
}

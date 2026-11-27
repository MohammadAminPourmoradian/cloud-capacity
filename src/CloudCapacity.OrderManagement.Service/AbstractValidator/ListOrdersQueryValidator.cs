using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;
using FluentValidation;

namespace CloudCapacity.OrderManagement.Service.AbstractValidator;

public sealed class ListOrdersQueryValidator : CustomerOrderValidator<ListOrdersQuery>
{
    public ListOrdersQueryValidator()
    {
        RuleFor(query => query)
            .Must(query => query.Page is >= 1 and <= 100_000 && query.PageSize is >= 1 and <= 100)
            .WithErrorCode("INVALID_PAGINATION")
            .WithMessage("Use page 1–100000 and pageSize 1–100.");
    }
}

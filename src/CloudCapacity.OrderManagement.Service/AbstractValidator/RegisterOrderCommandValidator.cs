using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;
using FluentValidation;

namespace CloudCapacity.OrderManagement.Service.AbstractValidator;

public sealed class RegisterOrderCommandValidator : CustomerOrderValidator<RegisterOrderCommand>
{
    public RegisterOrderCommandValidator()
    {
        RuleFor(command => command)
            .Must(command => !string.IsNullOrWhiteSpace(command.Key) && command.Key.Length <= 128 &&
                !string.IsNullOrWhiteSpace(command.Region) && command.Region.Length <= 32 &&
                command.Item is { Cpu: > 0, RamMiB: > 0, StorageGiB: > 0, PublicIpCount: >= 0 })
            .WithErrorCode("INVALID_ORDER")
            .WithMessage("Supply an idempotency key, one region and one VM request with positive CPU, RAM and storage and a non-negative IP count.");
    }
}

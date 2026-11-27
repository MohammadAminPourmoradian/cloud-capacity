using CloudCapacity.OrderManagement.Api.Models;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CloudCapacity.OrderManagement.Api.Controllers;

[ApiController]
[Route("api/customers/{customerId}/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("register-order")]
    public async Task<IActionResult> Register(string customerId, [FromHeader(Name = "Idempotency-Key")] string key,
        [FromBody] RegisterOrderRequestDto body, CancellationToken cancellationToken)
    {
        var command = new RegisterOrderCommand(customerId, key, body.Region, body.Item);
        var result = await mediator.Send(command, cancellationToken);
        return result.HasError ? BadRequest(result.Error) : Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(string customerId, Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetOrderQuery(customerId, id), cancellationToken);
        if (!result.HasError)
            return Ok(result);

        return result.Error?.Code == "ORDER_NOT_FOUND"
            ? NotFound(result.Error)
            : BadRequest(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> List(string customerId, CancellationToken cancellationToken,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new ListOrdersQuery(customerId, page, pageSize), cancellationToken);
        return result.HasError ? BadRequest(result.Error) : Ok(result.Orders);
    }

    [HttpPost("{id:guid}/finalize")]
    public Task<IActionResult> FinalizeOrder(string customerId, Guid id, CancellationToken cancellationToken) =>
        CompleteAsync(customerId, id, OrderStatus.Finalized, cancellationToken);

    [HttpPost("{id:guid}/cancel")]
    public Task<IActionResult> CancelOrder(string customerId, Guid id, CancellationToken cancellationToken) =>
        CompleteAsync(customerId, id, OrderStatus.Cancelled, cancellationToken);

    private async Task<IActionResult> CompleteAsync(string customerId, Guid id, OrderStatus targetStatus,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CompleteOrderCommand(customerId, id, targetStatus), cancellationToken);
        return result.HasError ? BadRequest(result.Error) : Ok(result);
    }

}

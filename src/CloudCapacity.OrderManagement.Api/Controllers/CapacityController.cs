using System.ComponentModel.DataAnnotations;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Capacity;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CloudCapacity.OrderManagement.Api.Controllers;

[ApiController]
[Route("api/capacity")]
public sealed class CapacityController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery, Required] string region, CancellationToken cancellationToken)
    {
        var capacity = await mediator.Send(new GetCapacityQuery(region), cancellationToken);
        return Ok(capacity);
    }
}

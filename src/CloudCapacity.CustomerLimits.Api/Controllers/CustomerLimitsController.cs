using System.Collections.Frozen;
using CloudCapacity.CustomerLimits.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace CloudCapacity.CustomerLimits.Api.Controllers;

[ApiController]
[Route("internal/customers/{customerId}/limits")]
public sealed class CustomerLimitsController : ControllerBase
{
    private static readonly FrozenDictionary<string, CustomerLimitsResponseDto> Limits =
        new Dictionary<string, CustomerLimitsResponseDto>(StringComparer.Ordinal)
        {
            ["alice"] = new(8, 16_384, 250, 2),
            ["bob"] = new(4, 8_192, 100, 1),
            ["carol"] = new(16, 32_768, 500, 3)
        }.ToFrozenDictionary(StringComparer.Ordinal);

    [HttpGet]
    public IActionResult Get(string customerId) =>
        Limits.TryGetValue(customerId, out var limits)
            ? Ok(new { data = limits })
            : NotFound(new { error = new { code = "CUSTOMER_NOT_FOUND", message = "Customer was not found." } });
}

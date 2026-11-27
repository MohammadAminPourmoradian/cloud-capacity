using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Api.Models;

public sealed class RegisterOrderRequestDto
{
    public required string Region { get; set; }
    public required VmRequest Item { get; set; }
}


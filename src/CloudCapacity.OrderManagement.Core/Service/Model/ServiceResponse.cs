using System.Text.Json.Serialization;

namespace CloudCapacity.OrderManagement.Core.Service.Model;

public sealed record ServiceError(string Code, string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Details = null);

public abstract class ServiceResponse
{
    [JsonIgnore]
    public ServiceError? Error { get; init; }

    [JsonIgnore]
    public bool HasError => Error is not null;
}

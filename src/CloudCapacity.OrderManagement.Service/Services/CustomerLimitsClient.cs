using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using CloudCapacity.OrderManagement.Core.Service.Model;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace CloudCapacity.OrderManagement.Service.Services;

public sealed class CustomerLimitsClient(IHttpClientFactory httpClientFactory, IMemoryCache cache, IConfiguration configuration)
    : ICustomerLimitsClient
{
    public const string ClientName = "customer-limits";

    private readonly TimeSpan _cacheLifetime =
        TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("CustomerLimits:CacheSeconds", 30), 0, 300));

    public async Task<CustomerLimits?> GetAsync(string customerId, CancellationToken cancellationToken)
    {
        var key = $"customer-limits:{customerId}";
        if (cache.TryGetValue<CustomerLimits>(key, out var cached) && cached is not null)
            return cached;

        using var httpClient = httpClientFactory.CreateClient(ClientName);
        using var response = await httpClient.GetAsync(
            $"internal/customers/{Uri.EscapeDataString(customerId)}/limits", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LimitsResponse>(cancellationToken);
        var data = result?.Data;
        if (data is null || data.Cpu < 0 || data.RamMiB < 0 || data.StorageGiB < 0 || data.PublicIp < 0)
            throw new JsonException("Invalid quota response.");

        var limits = new CustomerLimits(data.Cpu, data.RamMiB, data.StorageGiB, data.PublicIp);
        if (_cacheLifetime > TimeSpan.Zero)
            cache.Set(key, limits, _cacheLifetime);

        return limits;
    }

    private sealed record LimitsResponse([property: JsonRequired] LimitsData? Data);

    private sealed record LimitsData(
        [property: JsonRequired] long Cpu,
        [property: JsonRequired] long RamMiB,
        [property: JsonRequired] long StorageGiB,
        [property: JsonRequired] long PublicIp);
}

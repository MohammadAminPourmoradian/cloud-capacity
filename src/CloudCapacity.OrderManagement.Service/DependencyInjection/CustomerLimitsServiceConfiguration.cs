using CloudCapacity.OrderManagement.Service.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace CloudCapacity.OrderManagement.Service.DependencyInjection;

public static class CustomerLimitsServiceConfiguration
{
    public static IServiceCollection AddCustomerLimitsClient(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.AddHttpClient(CustomerLimitsClient.ClientName, client =>
            client.BaseAddress = new Uri(configuration["CustomerLimits:BaseUrl"]
                ?? throw new InvalidOperationException("Missing Customer Limits base URL.")))
            .AddResilienceHandler("customer-limits", pipeline => pipeline
                .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = 0.5,
                    MinimumThroughput = 3,
                    SamplingDuration = TimeSpan.FromSeconds(20),
                    BreakDuration = TimeSpan.FromSeconds(10)
                })
                .AddTimeout(TimeSpan.FromSeconds(2)));

        return services;
    }
}

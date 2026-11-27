using System.Globalization;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CloudCapacity.OrderManagement.Api.DependencyInjection;
using CloudCapacity.OrderManagement.Api.Results;
using CloudCapacity.OrderManagement.Core.Service.Model;
using CloudCapacity.OrderManagement.DAL.EF.Context;
using CloudCapacity.OrderManagement.DAL.EF.DependencyInjection;
using CloudCapacity.OrderManagement.Service.DependencyInjection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options => options.Filters.Add<ApiResultFilter>()).AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOrderPersistence(builder.Configuration.GetConnectionString("Orders")
    ?? throw new InvalidOperationException("Missing Orders database connection string."));
builder.Services.AddOrderApplication(builder.Configuration);
builder.Services.RegisterServices();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
        RateLimitPartition.GetConcurrencyLimiter("orders-api", _ => new ConcurrencyLimiterOptions
        {
            PermitLimit = 32,
            QueueLimit = 0
        }));
    options.AddPolicy("register-order", context =>
    {
        var customerId = context.Request.RouteValues["customerId"]?.ToString();
        return RateLimitPartition.GetFixedWindowLimiter(
            customerId is { Length: > 0 and <= 64 } ? customerId : "<unassigned>",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
    options.OnRejected = async (context, cancellationToken) =>
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var value)
            ? Math.Max(1, (int)Math.Ceiling(value.TotalSeconds))
            : 1;
        context.HttpContext.Response.Headers.RetryAfter = retryAfter.ToString(CultureInfo.InvariantCulture);
        await ApiResult.WriteErrorAsync(context.HttpContext, StatusCodes.Status429TooManyRequests,
            new ServiceError("RATE_LIMIT_EXCEEDED", "Too many requests. Retry after the indicated delay."),
            cancellationToken);
    };
});

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = ApiResult.WriteStatusErrorAsync,
    StatusCodeSelector = exception => exception is BadHttpRequestException request
        ? request.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages(status => ApiResult.WriteStatusErrorAsync(status.HttpContext));
app.UseRateLimiter();
app.MapControllers();
app.MapGet("/health/live", () => Results.Ok(new ApiResult<object?>(null)));
app.MapGet("/health/ready", async (ApplicationDbContext database, CancellationToken cancellationToken) =>
    await database.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok(new ApiResult<object?>(null))
        : Results.StatusCode(503));
await app.RunAsync();

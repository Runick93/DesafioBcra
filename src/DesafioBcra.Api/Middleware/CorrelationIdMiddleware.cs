using DesafioBcra.Infrastructure.Observability;
using Serilog.Context;

namespace DesafioBcra.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICorrelationIdAccessor correlationIdAccessor)
    {
        string correlationId = context.Request.Headers.TryGetValue(ICorrelationIdAccessor.HeaderName, out var headerValues)
            && !string.IsNullOrWhiteSpace(headerValues.FirstOrDefault())
            ? headerValues.First()!.Trim()
            : Guid.NewGuid().ToString();

        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[ICorrelationIdAccessor.HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (correlationIdAccessor.BeginScope(correlationId))
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}

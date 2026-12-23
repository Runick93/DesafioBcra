using DesafioBcra.Infrastructure.Observability;

namespace DesafioBcra.Infrastructure.Bcra;

public sealed class CorrelationIdDelegatingHandler(ICorrelationIdAccessor correlationIdAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? correlationId = correlationIdAccessor.CorrelationId;

        if (!string.IsNullOrWhiteSpace(correlationId) && !request.Headers.Contains(ICorrelationIdAccessor.HeaderName))
        {
            request.Headers.TryAddWithoutValidation(ICorrelationIdAccessor.HeaderName, correlationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

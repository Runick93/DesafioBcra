namespace DesafioBcra.Infrastructure.Observability;

public interface ICorrelationIdAccessor
{
    const string HeaderName = "X-Correlation-ID";

    string? CorrelationId { get; }

    IDisposable BeginScope(string correlationId);
}

public sealed class CorrelationIdAccessor : ICorrelationIdAccessor
{
    private static readonly AsyncLocal<string?> Current = new();

    public string? CorrelationId => Current.Value;

    public IDisposable BeginScope(string correlationId)
    {
        string? previous = Current.Value;
        Current.Value = correlationId;
        return new Scope(previous);
    }

    private sealed class Scope(string? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Current.Value = previous;
            _disposed = true;
        }
    }
}

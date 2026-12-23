namespace DesafioBcra.Infrastructure.Bcra;

public enum BcraCircuitState
{
    Closed,
    Open,
    HalfOpen
}

public interface IBcraCircuitBreakerState
{
    BcraCircuitState State { get; }
    DateTimeOffset? LastStateChangeUtc { get; }
    string? LastReason { get; }
    void SetState(BcraCircuitState state, string? reason = null);
}

public sealed class BcraCircuitBreakerState : IBcraCircuitBreakerState
{
    private readonly Lock _lock = new();
    private BcraCircuitState _state = BcraCircuitState.Closed;
    private DateTimeOffset? _lastStateChangeUtc;
    private string? _lastReason;

    public BcraCircuitState State
    {
        get { lock (_lock) return _state; }
    }

    public DateTimeOffset? LastStateChangeUtc
    {
        get { lock (_lock) return _lastStateChangeUtc; }
    }

    public string? LastReason
    {
        get { lock (_lock) return _lastReason; }
    }

    public void SetState(BcraCircuitState state, string? reason = null)
    {
        lock (_lock)
        {
            _state = state;
            _lastStateChangeUtc = DateTimeOffset.UtcNow;
            _lastReason = reason;
        }
    }
}

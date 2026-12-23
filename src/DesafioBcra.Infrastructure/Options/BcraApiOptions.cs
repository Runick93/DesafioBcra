using System.ComponentModel.DataAnnotations;

namespace DesafioBcra.Infrastructure.Options;

public sealed class BcraApiOptions
{
    public const string SectionName = "BcraApi";

    [Required]
    [Url]
    public string BaseAddress { get; set; } = string.Empty;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 5;

    [Range(0, 10)]
    public int RetryCount { get; set; } = 3;

    [Range(50, 30000)]
    public int RetryBaseDelayMilliseconds { get; set; } = 500;

    [Range(1, 100)]
    public int CircuitBreakerFailures { get; set; } = 5;

    [Range(1, 300)]
    public int CircuitBreakerDurationSeconds { get; set; } = 30;
}

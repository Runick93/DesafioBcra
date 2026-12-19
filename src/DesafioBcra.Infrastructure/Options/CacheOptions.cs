using System.ComponentModel.DataAnnotations;

namespace DesafioBcra.Infrastructure.Options;

public sealed class CacheOptions
{
    public const string SectionName = "CacheOptions";

    [Range(1, int.MaxValue)]
    public int BcraExpirationSeconds { get; set; } = 3600;
}

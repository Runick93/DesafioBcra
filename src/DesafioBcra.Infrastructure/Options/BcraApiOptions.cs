using System.ComponentModel.DataAnnotations;

namespace DesafioBcra.Infrastructure.Options;

public sealed class BcraApiOptions
{
    public const string SectionName = "BcraApi";

    [Required]
    [Url]
    public string BaseAddress { get; set; } = string.Empty;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 30;
}

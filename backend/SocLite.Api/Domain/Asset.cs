namespace SocLite.Api.Domain;

/// <summary>
/// Ativo monitorado (servidor, estação, aplicação, etc.).
/// </summary>
public class Asset
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public AssetType Type { get; set; }

    public string? IpAddress { get; set; }

    public string? Hostname { get; set; }

    public Criticality Criticality { get; set; }

    public string? Owner { get; set; }

    public DateTime CreatedAt { get; set; }
}

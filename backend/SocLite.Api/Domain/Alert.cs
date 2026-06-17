namespace SocLite.Api.Domain;

/// <summary>
/// Alerta gerado por uma regra de detecção (ADR-005, ADR-007).
/// </summary>
public class Alert
{
    public Guid Id { get; set; }

    // Vínculo de verdade com a regra (FK).
    public Guid RuleId { get; set; }
    public DetectionRule Rule { get; set; } = null!;

    // Snapshots denormalizados, legíveis e imunes a alterações futuras da regra.
    public string RuleName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Severity Severity { get; set; }

    public AlertStatus Status { get; set; }

    // Chave de supressão de duplicados (ADR-007).
    public string DedupKey { get; set; } = string.Empty;

    // Denormalizados para exibição rápida.
    public Guid? AssetId { get; set; }
    public Asset? Asset { get; set; }
    public string? Username { get; set; }
    public string? SourceIp { get; set; }

    public Guid? RecommendedPlaybookId { get; set; }
    public Playbook? RecommendedPlaybook { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}

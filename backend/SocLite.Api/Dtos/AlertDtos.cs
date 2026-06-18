namespace SocLite.Api.Dtos;

// DTOs de alertas (Tarefa 8). Enums trafegam como string (ADR-005). Um único
// AlertResponse atende lista e detalhe — os campos pedidos são os mesmos.

/// <summary>Dados de um alerta (usado em lista e detalhe).</summary>
public record AlertResponse(
    Guid Id,
    Guid RuleId,
    string RuleName,
    string Title,
    string Description,
    string Severity,
    string Status,
    string DedupKey,
    Guid? AssetId,
    string? AssetName,
    string? Username,
    string? SourceIp,
    Guid? RecommendedPlaybookId,
    string? RecommendedPlaybookKey,
    string? RecommendedPlaybookTitle,
    DateTime CreatedAt,
    DateTime? ClosedAt);

/// <summary>Payload para atualização de status de um alerta.</summary>
public record UpdateAlertStatusRequest(string? Status);

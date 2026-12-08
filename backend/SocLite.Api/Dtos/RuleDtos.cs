namespace SocLite.Api.Dtos;

// DTOs da gestão de regras (Tarefa 12). Enums trafegam como string (ADR-005).
// Name e EventType são só leitura: o seed casa a regra pelo nome e o RuleEngine
// casa a classe de avaliação pelo tipo de evento (ADR-002).

/// <summary>Dados de uma regra de detecção (usado em lista e detalhe).</summary>
public record DetectionRuleResponse(
    Guid Id,
    string Name,
    string Description,
    string EventType,
    string Severity,
    int? Threshold,
    int? TimeWindowMinutes,
    bool Enabled,
    bool UsesThresholdAndWindow,
    Guid? RecommendedPlaybookId,
    string? RecommendedPlaybookTitle,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>
/// Payload do PUT de uma regra: substitui todos os campos editáveis. Threshold e
/// TimeWindowMinutes são obrigatórios nas regras de contagem e devem vir nulos nas
/// demais; RecommendedPlaybookId nulo remove o playbook recomendado.
/// </summary>
public record UpdateDetectionRuleRequest(
    string? Description,
    string? Severity,
    bool? Enabled,
    int? Threshold,
    int? TimeWindowMinutes,
    Guid? RecommendedPlaybookId);

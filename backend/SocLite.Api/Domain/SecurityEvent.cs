namespace SocLite.Api.Domain;

/// <summary>
/// Evento de segurança recebido pela API. A ingestão é implementada na Tarefa 6.
/// </summary>
public class SecurityEvent
{
    public Guid Id { get; set; }

    // Opcional: nem todo evento mapeia a um ativo conhecido (ADR-005).
    public Guid? AssetId { get; set; }
    public Asset? Asset { get; set; }

    public EventType EventType { get; set; }

    public string? Username { get; set; }

    public string? SourceIp { get; set; }

    public Severity Severity { get; set; }

    public string Message { get; set; } = string.Empty;

    // Dados crus/variáveis, armazenados como jsonb (texto JSON). Tratar como não confiável.
    public string? RawData { get; set; }

    public DateTime OccurredAt { get; set; }

    public DateTime CreatedAt { get; set; }
}

namespace SocLite.Api.Domain;

/// <summary>
/// Regra de detecção: apenas metadados/parâmetros configuráveis (ADR-002).
/// A lógica de avaliação fica no código, na Tarefa 7.
/// </summary>
public class DetectionRule
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public EventType EventType { get; set; }

    public Severity Severity { get; set; }

    // Opcionais: usados por regras de contagem (ex.: > 5 em 10 minutos).
    public int? Threshold { get; set; }
    public int? TimeWindowMinutes { get; set; }

    public bool Enabled { get; set; }

    public Guid? RecommendedPlaybookId { get; set; }
    public Playbook? RecommendedPlaybook { get; set; }

    public DateTime CreatedAt { get; set; }

    // Última alteração feita pela gestão de regras (Tarefa 12). Nulo enquanto a
    // regra mantém os valores do seed.
    public DateTime? UpdatedAt { get; set; }
}

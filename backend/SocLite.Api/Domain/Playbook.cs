namespace SocLite.Api.Domain;

/// <summary>
/// Playbook de resposta recomendado para um tipo de alerta.
/// </summary>
public class Playbook
{
    public Guid Id { get; set; }

    // Identificador estável usado no seed para vincular regras a playbooks.
    public string Key { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    // Lista ordenada de passos, armazenada como jsonb (ver decisão na Tarefa 2).
    public List<string> Steps { get; set; } = new();

    public DateTime CreatedAt { get; set; }
}

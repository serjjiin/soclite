namespace SocLite.Api.Dtos;

// DTOs de playbooks (Tarefa 8). Um único DTO atende lista e detalhe; há poucos
// playbooks, então devolver os steps na lista é simples e barato.

/// <summary>Dados de um playbook de resposta.</summary>
public record PlaybookResponse(
    Guid Id,
    string Key,
    string Title,
    string Description,
    IReadOnlyList<string> Steps,
    DateTime CreatedAt);

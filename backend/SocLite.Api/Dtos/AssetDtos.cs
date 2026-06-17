namespace SocLite.Api.Dtos;

// DTOs do CRUD de Assets (Tarefa 4). Enums trafegam como string (ADR-005),
// validados contra os enums do domínio pelos validadores em Validators/.

/// <summary>Dados retornados de um ativo.</summary>
public record AssetResponse(
    Guid Id,
    string Name,
    string Type,
    string? IpAddress,
    string? Hostname,
    string Criticality,
    string? Owner,
    DateTime CreatedAt);

/// <summary>Payload para criação de um ativo.</summary>
public record CreateAssetRequest(
    string? Name,
    string? Type,
    string? IpAddress,
    string? Hostname,
    string? Criticality,
    string? Owner);

/// <summary>Payload para atualização de um ativo.</summary>
public record UpdateAssetRequest(
    string? Name,
    string? Type,
    string? IpAddress,
    string? Hostname,
    string? Criticality,
    string? Owner);

using System.Text.Json;

namespace SocLite.Api.Dtos;

// DTOs da ingestão/listagem de eventos (Tarefa 6). Enums trafegam como string
// (ADR-005). rawData trafega como objeto JSON e é persistido em jsonb.

/// <summary>Payload de criação de um evento de segurança.</summary>
public record CreateSecurityEventRequest(
    Guid? AssetId,
    string? EventType,
    string? Username,
    string? SourceIp,
    string? Severity,
    string? Message,
    JsonElement? RawData,
    DateTime? OccurredAt);

/// <summary>Dados retornados de um evento de segurança.</summary>
public record SecurityEventResponse(
    Guid Id,
    Guid? AssetId,
    string? AssetName,
    string EventType,
    string? Username,
    string? SourceIp,
    string Severity,
    string Message,
    JsonElement? RawData,
    DateTime OccurredAt,
    DateTime CreatedAt);

/// <summary>Resposta do POST de ingestão. alertsCreated é sempre 0 até a Tarefa 7.</summary>
public record CreateSecurityEventResponse(
    Guid EventId,
    int AlertsCreated);

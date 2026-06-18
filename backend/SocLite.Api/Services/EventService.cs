using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

/// <summary>Desfecho da ingestão de um evento.</summary>
public enum EventWriteStatus
{
    Success,
    AssetNotFound
}

public record EventWriteResult(EventWriteStatus Status, SecurityEvent? Event, int AlertsCreated = 0);

public interface IEventService
{
    Task<IReadOnlyList<SecurityEventResponse>> GetRecentAsync(int limit);
    Task<SecurityEventResponse?> GetByIdAsync(Guid id);
    Task<EventWriteResult> CreateAsync(CreateSecurityEventRequest request);
}

/// <summary>
/// Ingestão e listagem de eventos de segurança (Tarefa 6). O controller é fino e
/// delega aqui. Após persistir o evento, o motor de regras é avaliado de forma
/// síncrona (Tarefa 7, ADR-003) e pode gerar alertas.
/// </summary>
public class EventService : IEventService
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 200;

    private readonly AppDbContext _db;
    private readonly IRuleEngine _ruleEngine;

    public EventService(AppDbContext db, IRuleEngine ruleEngine)
    {
        _db = db;
        _ruleEngine = ruleEngine;
    }

    public async Task<IReadOnlyList<SecurityEventResponse>> GetRecentAsync(int limit)
    {
        var take = Math.Clamp(limit, 1, MaxLimit);

        var events = await _db.SecurityEvents
            .Include(e => e.Asset)
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.CreatedAt)
            .Take(take)
            .ToListAsync();

        return events.Select(Map).ToList();
    }

    public async Task<SecurityEventResponse?> GetByIdAsync(Guid id)
    {
        var ev = await _db.SecurityEvents
            .Include(e => e.Asset)
            .FirstOrDefaultAsync(e => e.Id == id);

        return ev is null ? null : Map(ev);
    }

    public async Task<EventWriteResult> CreateAsync(CreateSecurityEventRequest request)
    {
        // Existência do ativo é estado de banco — validada aqui (não no validator),
        // seguindo o mesmo padrão do AssetService (DuplicateName).
        if (request.AssetId is { } assetId &&
            !await _db.Assets.AnyAsync(a => a.Id == assetId))
        {
            return new EventWriteResult(EventWriteStatus.AssetNotFound, null);
        }

        var ev = new SecurityEvent
        {
            AssetId = request.AssetId,
            EventType = Enum.Parse<EventType>(request.EventType!),
            Username = Normalize(request.Username),
            SourceIp = Normalize(request.SourceIp),
            Severity = Enum.Parse<Severity>(request.Severity!),
            Message = request.Message!.Trim(),
            // rawData é dado não confiável (ADR-005): guardado como texto JSON em jsonb.
            RawData = request.RawData is { } raw ? raw.GetRawText() : null,
            OccurredAt = NormalizeUtc(request.OccurredAt!.Value),
            CreatedAt = DateTime.UtcNow
        };

        _db.SecurityEvents.Add(ev);
        await _db.SaveChangesAsync();

        // Avaliação síncrona das regras após persistir o evento (ADR-003).
        var alertsCreated = await _ruleEngine.EvaluateAsync(ev);

        return new EventWriteResult(EventWriteStatus.Success, ev, alertsCreated);
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Datas são armazenadas em UTC (DATA_MODEL). Timestamps sem fuso são tratados
    // como UTC; com fuso, convertidos para UTC.
    private static DateTime NormalizeUtc(DateTime value)
        => value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static SecurityEventResponse Map(SecurityEvent e) => new(
        e.Id,
        e.AssetId,
        e.Asset?.Name,
        e.EventType.ToString(),
        e.Username,
        e.SourceIp,
        e.Severity.ToString(),
        e.Message,
        ParseRawData(e.RawData),
        e.OccurredAt,
        e.CreatedAt);

    // Devolve o rawData como JSON real (e não string escapada) no response.
    private static JsonElement? ParseRawData(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }
}

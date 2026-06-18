using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

/// <summary>Desfecho da atualização de status de um alerta.</summary>
public enum AlertWriteStatus
{
    Success,
    NotFound
}

public record AlertStatusResult(AlertWriteStatus Status, AlertResponse? Alert);

public interface IAlertService
{
    Task<IReadOnlyList<AlertResponse>> GetAllAsync(AlertStatus? status, Severity? severity, int limit);
    Task<AlertResponse?> GetByIdAsync(Guid id);
    Task<AlertStatusResult> UpdateStatusAsync(Guid id, AlertStatus status);
}

/// <summary>
/// Consulta e tratamento de alertas (Tarefa 8). O controller é fino e delega aqui.
/// </summary>
public class AlertService : IAlertService
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 200;

    private static readonly AlertStatus[] ClosedStatuses =
        { AlertStatus.Resolved, AlertStatus.FalsePositive };

    private readonly AppDbContext _db;

    public AlertService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<AlertResponse>> GetAllAsync(AlertStatus? status, Severity? severity, int limit)
    {
        var take = Math.Clamp(limit, 1, MaxLimit);

        var query = _db.Alerts
            .Include(a => a.Asset)
            .Include(a => a.RecommendedPlaybook)
            .AsQueryable();

        if (status is { } s)
            query = query.Where(a => a.Status == s);

        if (severity is { } sev)
            query = query.Where(a => a.Severity == sev);

        var alerts = await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync();

        return alerts.Select(AlertMapper.ToResponse).ToList();
    }

    public async Task<AlertResponse?> GetByIdAsync(Guid id)
    {
        var alert = await _db.Alerts
            .Include(a => a.Asset)
            .Include(a => a.RecommendedPlaybook)
            .FirstOrDefaultAsync(a => a.Id == id);

        return alert is null ? null : AlertMapper.ToResponse(alert);
    }

    public async Task<AlertStatusResult> UpdateStatusAsync(Guid id, AlertStatus status)
    {
        var alert = await _db.Alerts
            .Include(a => a.Asset)
            .Include(a => a.RecommendedPlaybook)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (alert is null)
            return new AlertStatusResult(AlertWriteStatus.NotFound, null);

        alert.Status = status;

        // Estados de encerramento carimbam ClosedAt (preservando o original em
        // transições closed->closed); estados ativos limpam ClosedAt.
        if (ClosedStatuses.Contains(status))
            alert.ClosedAt ??= DateTime.UtcNow;
        else
            alert.ClosedAt = null;

        await _db.SaveChangesAsync();

        return new AlertStatusResult(AlertWriteStatus.Success, AlertMapper.ToResponse(alert));
    }
}

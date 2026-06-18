using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync();
}

/// <summary>
/// Resumo de indicadores para o dashboard (Tarefa 8). Contagens simples sobre
/// eventos e alertas — suficiente e performático para o volume do MVP.
/// </summary>
public class DashboardService : IDashboardService
{
    private const int LatestAlertsCount = 5;

    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db) => _db = db;

    public async Task<DashboardSummaryResponse> GetSummaryAsync()
    {
        var cutoff = DateTime.UtcNow.AddHours(-24);

        var totalEvents = await _db.SecurityEvents.CountAsync();
        var eventsLast24h = await _db.SecurityEvents.CountAsync(e => e.CreatedAt >= cutoff);

        var totalAlerts = await _db.Alerts.CountAsync();
        var alertsLast24h = await _db.Alerts.CountAsync(a => a.CreatedAt >= cutoff);

        // Contagens agregadas por status e severidade (uma query cada).
        var statusGroups = await _db.Alerts
            .GroupBy(a => a.Status)
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .ToListAsync();

        var severityGroups = await _db.Alerts
            .GroupBy(a => a.Severity)
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .ToListAsync();

        // Dicionários com todas as chaves do enum (default 0).
        var alertsByStatus = Enum.GetValues<AlertStatus>()
            .ToDictionary(
                s => s.ToString(),
                s => statusGroups.FirstOrDefault(g => g.Key == s)?.Count ?? 0);

        var alertsBySeverity = Enum.GetValues<Severity>()
            .ToDictionary(
                s => s.ToString(),
                s => severityGroups.FirstOrDefault(g => g.Key == s)?.Count ?? 0);

        var latest = await _db.Alerts
            .Include(a => a.Asset)
            .Include(a => a.RecommendedPlaybook)
            .OrderByDescending(a => a.CreatedAt)
            .Take(LatestAlertsCount)
            .ToListAsync();

        return new DashboardSummaryResponse(
            TotalEvents: totalEvents,
            TotalAlerts: totalAlerts,
            OpenAlerts: alertsByStatus[nameof(AlertStatus.Open)],
            InAnalysisAlerts: alertsByStatus[nameof(AlertStatus.InAnalysis)],
            ContainedAlerts: alertsByStatus[nameof(AlertStatus.Contained)],
            ResolvedAlerts: alertsByStatus[nameof(AlertStatus.Resolved)],
            FalsePositiveAlerts: alertsByStatus[nameof(AlertStatus.FalsePositive)],
            CriticalAlerts: alertsBySeverity[nameof(Severity.Critical)],
            HighAlerts: alertsBySeverity[nameof(Severity.High)],
            EventsLast24h: eventsLast24h,
            AlertsLast24h: alertsLast24h,
            AlertsBySeverity: alertsBySeverity,
            AlertsByStatus: alertsByStatus,
            LatestAlerts: latest.Select(AlertMapper.ToResponse).ToList());
    }
}

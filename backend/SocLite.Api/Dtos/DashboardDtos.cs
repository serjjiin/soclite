namespace SocLite.Api.Dtos;

// DTO do resumo de dashboard (Tarefa 8). Indicadores básicos para o MVP, sem
// agregações complexas. Chaves dos dicionários são os nomes dos enums (string).

/// <summary>Resumo básico de indicadores para o dashboard.</summary>
public record DashboardSummaryResponse(
    int TotalEvents,
    int TotalAlerts,
    int OpenAlerts,
    int InAnalysisAlerts,
    int ContainedAlerts,
    int ResolvedAlerts,
    int FalsePositiveAlerts,
    int CriticalAlerts,
    int HighAlerts,
    int EventsLast24h,
    int AlertsLast24h,
    IReadOnlyDictionary<string, int> AlertsBySeverity,
    IReadOnlyDictionary<string, int> AlertsByStatus,
    IReadOnlyList<AlertResponse> LatestAlerts);

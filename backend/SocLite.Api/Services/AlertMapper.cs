using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

/// <summary>
/// Mapeia <see cref="Alert"/> para <see cref="AlertResponse"/>. Compartilhado entre
/// o AlertService e o DashboardService. Espera que as navegações <c>Asset</c> e
/// <c>RecommendedPlaybook</c> tenham sido carregadas (Include) quando aplicável.
/// </summary>
public static class AlertMapper
{
    public static AlertResponse ToResponse(Alert a) => new(
        a.Id,
        a.RuleId,
        a.RuleName,
        a.Title,
        a.Description,
        a.Severity.ToString(),
        a.Status.ToString(),
        a.DedupKey,
        a.AssetId,
        a.Asset?.Name,
        a.Username,
        a.SourceIp,
        a.RecommendedPlaybookId,
        a.RecommendedPlaybook?.Key,
        a.RecommendedPlaybook?.Title,
        a.CreatedAt,
        a.ClosedAt);
}

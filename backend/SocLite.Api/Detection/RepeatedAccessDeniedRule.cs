using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Regra 5 — Acesso negado repetido (docs/DETECTION_RULES.md).
///
/// Dispara quando há <b>mais de</b> <c>Threshold</c> eventos <c>AccessDenied</c> para
/// a mesma entidade dentro da janela <c>TimeWindowMinutes</c> — ou seja, na 11ª
/// ocorrência quando o limite é 10. A contagem inclui o evento recém persistido.
///
/// Entidade de agrupamento: prioriza o <c>username</c> (mais preciso, centrado na
/// conta); quando ausente, recai sobre o <c>sourceIp</c>. Sem nenhum dos dois não há
/// como agrupar/deduplicar, e a regra não dispara. A <c>dedupKey</c> reflete a
/// entidade escolhida, alinhada ao texto "mesmo username ou sourceIp" da documentação.
/// </summary>
public class RepeatedAccessDeniedRule : IDetectionRule
{
    private const int DefaultThreshold = 10;
    private const int DefaultWindowMinutes = 15;

    private readonly AppDbContext _db;

    public RepeatedAccessDeniedRule(AppDbContext db) => _db = db;

    public EventType EventType => EventType.AccessDenied;

    public bool UsesThresholdAndWindow => true;

    public async Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default)
    {
        var threshold = config.Threshold ?? DefaultThreshold;
        var windowMinutes = config.TimeWindowMinutes ?? DefaultWindowMinutes;
        var windowStart = ev.OccurredAt.AddMinutes(-windowMinutes);

        var username = ev.Username?.Trim();
        var sourceIp = ev.SourceIp?.Trim();

        int count;
        string entity;
        string who;

        if (!string.IsNullOrWhiteSpace(username))
        {
            var lowered = username.ToLower();
            count = await _db.SecurityEvents.CountAsync(e =>
                e.EventType == EventType.AccessDenied &&
                e.Username != null && e.Username.ToLower() == lowered &&
                e.OccurredAt >= windowStart &&
                e.OccurredAt <= ev.OccurredAt, ct);
            entity = $"user:{lowered}";
            who = $"o usuário '{username}'";
        }
        else if (!string.IsNullOrWhiteSpace(sourceIp))
        {
            count = await _db.SecurityEvents.CountAsync(e =>
                e.EventType == EventType.AccessDenied &&
                e.SourceIp == sourceIp &&
                e.OccurredAt >= windowStart &&
                e.OccurredAt <= ev.OccurredAt, ct);
            entity = $"ip:{sourceIp}";
            who = $"o IP {sourceIp}";
        }
        else
        {
            // Sem username nem IP não há entidade para agrupar: não dispara.
            return null;
        }

        // "Mais de N" → dispara quando a contagem ultrapassa o threshold.
        if (count <= threshold)
            return null;

        return new Alert
        {
            RuleId = config.Id,
            RuleName = config.Name,
            Title = "Acessos negados repetidos",
            Description =
                $"Detectados {count} acessos negados (AccessDenied) para {who} em " +
                $"{windowMinutes} minutos (limite: {threshold}).",
            Severity = config.Severity,
            Status = AlertStatus.Open,
            DedupKey = $"rule:{config.Id}:{entity}",
            AssetId = ev.AssetId,
            Username = username,
            SourceIp = sourceIp,
            RecommendedPlaybookId = config.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };
    }
}

using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Regra 1 — Múltiplas falhas de login (docs/DETECTION_RULES.md).
///
/// Dispara quando há <b>mais de</b> <c>Threshold</c> eventos <c>LoginFailed</c>
/// para o mesmo <c>username</c> dentro da janela <c>TimeWindowMinutes</c> — ou
/// seja, na 6ª falha quando o threshold é 5. A contagem inclui o evento recém
/// persistido. Se o <c>username</c> estiver vazio, a regra não dispara.
/// </summary>
public class MultipleFailedLoginsRule : IDetectionRule
{
    private const int DefaultThreshold = 5;
    private const int DefaultWindowMinutes = 10;

    private readonly AppDbContext _db;

    public MultipleFailedLoginsRule(AppDbContext db) => _db = db;

    public EventType EventType => EventType.LoginFailed;

    public bool UsesThresholdAndWindow => true;

    public async Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default)
    {
        // Sem username não há entidade para agrupar/deduplicar: não dispara.
        var username = ev.Username?.Trim();
        if (string.IsNullOrWhiteSpace(username))
            return null;

        var threshold = config.Threshold ?? DefaultThreshold;
        var windowMinutes = config.TimeWindowMinutes ?? DefaultWindowMinutes;
        var windowStart = ev.OccurredAt.AddMinutes(-windowMinutes);
        var loweredUser = username.ToLower();

        // Conta falhas de login do mesmo usuário (case-insensitive) na janela,
        // incluindo o evento atual. Usa o índice (Username, EventType, OccurredAt).
        var count = await _db.SecurityEvents.CountAsync(e =>
            e.EventType == EventType.LoginFailed &&
            e.Username != null && e.Username.ToLower() == loweredUser &&
            e.OccurredAt >= windowStart &&
            e.OccurredAt <= ev.OccurredAt, ct);

        // "Mais de N" → dispara quando a contagem ultrapassa o threshold.
        if (count <= threshold)
            return null;

        return new Alert
        {
            RuleId = config.Id,
            RuleName = config.Name,
            Title = $"Múltiplas falhas de login para o usuário {username}",
            Description =
                $"Detectadas {count} falhas de login (LoginFailed) para o usuário " +
                $"'{username}' em {windowMinutes} minutos (limite: {threshold}).",
            Severity = config.Severity,
            Status = AlertStatus.Open,
            DedupKey = $"rule:{config.Id}:username:{loweredUser}",
            AssetId = ev.AssetId,
            Username = username,
            SourceIp = ev.SourceIp,
            RecommendedPlaybookId = config.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };
    }
}

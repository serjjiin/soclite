using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Regra 3 — Criação de usuário privilegiado (docs/DETECTION_RULES.md).
///
/// Dispara sempre que chega um evento <c>AdminUserCreated</c>. É um evento discreto:
/// cada criação de conta privilegiada é potencialmente relevante e não deve ser
/// suprimida. Por isso a <c>dedupKey</c> inclui o id do evento, garantindo um alerta
/// por ocorrência (a supressão do RuleEngine nunca casa duas criações distintas).
/// </summary>
public class PrivilegedUserCreatedRule : IDetectionRule
{
    public EventType EventType => EventType.AdminUserCreated;

    public Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default)
    {
        var username = ev.Username?.Trim();

        var alert = new Alert
        {
            RuleId = config.Id,
            RuleName = config.Name,
            Title = "Novo usuário privilegiado criado",
            Description = string.IsNullOrWhiteSpace(username)
                ? "Criação de novo usuário privilegiado (AdminUserCreated)."
                : $"Criação de novo usuário privilegiado '{username}' (AdminUserCreated).",
            Severity = config.Severity,
            Status = AlertStatus.Open,
            DedupKey = $"rule:{config.Id}:event:{ev.Id}",
            AssetId = ev.AssetId,
            Username = username,
            SourceIp = ev.SourceIp,
            RecommendedPlaybookId = config.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };

        return Task.FromResult<Alert?>(alert);
    }
}

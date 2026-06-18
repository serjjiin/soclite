using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Regra 2 — Login administrativo fora do horário comercial (docs/DETECTION_RULES.md).
///
/// Dispara quando um evento <c>AdminLogin</c> ocorre fora do expediente — fim de
/// semana, antes das 08:00 ou a partir das 18:00 — considerando o fuso de negócio
/// configurável <c>SOCLITE_BUSINESS_TIMEZONE</c> (ADR-006). Regra stateless: avalia
/// apenas o instante do evento, sem consultar histórico.
///
/// Deduplicação por identidade + data local: um alerta por administrador por dia
/// (no fuso de negócio). Assim, vários logins fora de hora do mesmo admin no mesmo
/// dia geram um único alerta, mas um novo dia reabre a condição.
/// </summary>
public class AdminLoginAfterHoursRule : IDetectionRule
{
    private readonly BusinessHoursPolicy _businessHours;

    public AdminLoginAfterHoursRule(BusinessHoursPolicy businessHours) => _businessHours = businessHours;

    public EventType EventType => EventType.AdminLogin;

    public Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default)
    {
        // Dentro do horário comercial: comportamento esperado, não dispara.
        if (_businessHours.IsWithinBusinessHours(ev.OccurredAt))
            return Task.FromResult<Alert?>(null);

        var local = _businessHours.ToBusinessLocal(ev.OccurredAt);
        var localDate = local.ToString("yyyy-MM-dd");

        // Identidade para dedup: username quando houver; senão IP de origem; senão
        // o próprio evento (evita suprimir indevidamente quando não há identidade).
        var username = ev.Username?.Trim();
        var entity = !string.IsNullOrWhiteSpace(username)
            ? $"user:{username.ToLower()}"
            : !string.IsNullOrWhiteSpace(ev.SourceIp)
                ? $"ip:{ev.SourceIp}"
                : $"event:{ev.Id}";

        var who = !string.IsNullOrWhiteSpace(username)
            ? $"'{username}'"
            : !string.IsNullOrWhiteSpace(ev.SourceIp) ? $"do IP {ev.SourceIp}" : "(origem desconhecida)";

        var alert = new Alert
        {
            RuleId = config.Id,
            RuleName = config.Name,
            Title = "Login administrativo fora do horário comercial",
            Description =
                $"Login administrativo (AdminLogin) {who} às {local:HH:mm} de {localDate} " +
                $"(fuso de negócio), fora do horário comercial (seg–sex, 08:00–18:00).",
            Severity = config.Severity,
            Status = AlertStatus.Open,
            DedupKey = $"rule:{config.Id}:{entity}:date:{localDate}",
            AssetId = ev.AssetId,
            Username = username,
            SourceIp = ev.SourceIp,
            RecommendedPlaybookId = config.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };

        return Task.FromResult<Alert?>(alert);
    }
}

using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

public interface IRuleEngine
{
    /// <summary>
    /// Avalia o evento recém-persistido contra as regras habilitadas e cria os
    /// alertas resultantes (com supressão de duplicados). Retorna quantos alertas
    /// foram criados.
    /// </summary>
    Task<int> EvaluateAsync(SecurityEvent ev, CancellationToken ct = default);
}

/// <summary>
/// Motor de regras (ADR-002/003). Avaliação síncrona no request: para o evento
/// recém-salvo, carrega os parâmetros das regras habilitadas no banco, executa a
/// classe de regra correspondente e aplica a supressão de duplicados (ADR-007)
/// antes de criar cada alerta.
/// </summary>
public class RuleEngine : IRuleEngine
{
    // Estados ativos: enquanto houver alerta nestes status com a mesma dedupKey,
    // nenhum novo alerta é criado (ADR-007). Resolved/FalsePositive permitem reabrir.
    private static readonly AlertStatus[] ActiveStatuses =
        { AlertStatus.Open, AlertStatus.InAnalysis };

    private readonly AppDbContext _db;
    private readonly IEnumerable<IDetectionRule> _rules;

    public RuleEngine(AppDbContext db, IEnumerable<IDetectionRule> rules)
    {
        _db = db;
        _rules = rules;
    }

    public async Task<int> EvaluateAsync(SecurityEvent ev, CancellationToken ct = default)
    {
        // Apenas regras habilitadas que observam este tipo de evento.
        var configs = await _db.DetectionRules
            .Where(r => r.Enabled && r.EventType == ev.EventType)
            .ToListAsync(ct);

        var created = 0;

        foreach (var config in configs)
        {
            // Casa o registro de configuração com a classe de regra (por EventType).
            // No MVP há, no máximo, uma classe de regra por EventType; registros de
            // regra sem classe correspondente são ignorados.
            var rule = _rules.FirstOrDefault(r => r.EventType == config.EventType);
            if (rule is null)
                continue;

            var candidate = await rule.EvaluateAsync(ev, config, ct);
            if (candidate is null)
                continue;

            // Supressão de duplicados (ADR-007): pula se já há alerta ativo com a
            // mesma dedupKey.
            var alreadyActive = await _db.Alerts.AnyAsync(a =>
                a.DedupKey == candidate.DedupKey &&
                ActiveStatuses.Contains(a.Status), ct);

            if (alreadyActive)
                continue;

            _db.Alerts.Add(candidate);
            created++;
        }

        if (created > 0)
            await _db.SaveChangesAsync(ct);

        return created;
    }
}

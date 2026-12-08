using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

/// <summary>Desfecho de uma atualização de regra.</summary>
public enum RuleWriteStatus
{
    Success,
    NotFound,
    Invalid
}

/// <summary>
/// Resultado da atualização. Em <see cref="RuleWriteStatus.Invalid"/>, <c>Field</c> e
/// <c>Error</c> dizem qual campo foi rejeitado, no mesmo formato do validador.
/// </summary>
public record RuleWriteResult(
    RuleWriteStatus Status,
    DetectionRuleResponse? Rule,
    string? Field = null,
    string? Error = null);

public interface IRuleService
{
    Task<IReadOnlyList<DetectionRuleResponse>> GetAllAsync();
    Task<DetectionRuleResponse?> GetByIdAsync(Guid id);
    Task<RuleWriteResult> UpdateAsync(Guid id, UpdateDetectionRuleRequest request);
}

/// <summary>
/// Gestão de regras de detecção (Tarefa 12, ADR-002/008). Edita apenas os parâmetros
/// guardados no banco; a lógica de cada regra continua no código. O RuleEngine relê
/// a configuração a cada evento, então a alteração vale a partir do próximo evento.
/// </summary>
public class RuleService : IRuleService
{
    private readonly AppDbContext _db;
    private readonly IEnumerable<IDetectionRule> _rules;

    public RuleService(AppDbContext db, IEnumerable<IDetectionRule> rules)
    {
        _db = db;
        _rules = rules;
    }

    public async Task<IReadOnlyList<DetectionRuleResponse>> GetAllAsync()
    {
        var rules = await _db.DetectionRules
            .Include(r => r.RecommendedPlaybook)
            .ToListAsync();

        // Ordem do enum EventType (aproxima a numeração de docs/DETECTION_RULES.md).
        // Ordenado em memória porque o enum é persistido como string (ADR-005).
        return rules
            .OrderBy(r => r.EventType)
            .ThenBy(r => r.Name)
            .Select(Map)
            .ToList();
    }

    public async Task<DetectionRuleResponse?> GetByIdAsync(Guid id)
    {
        var rule = await _db.DetectionRules
            .Include(r => r.RecommendedPlaybook)
            .FirstOrDefaultAsync(r => r.Id == id);

        return rule is null ? null : Map(rule);
    }

    public async Task<RuleWriteResult> UpdateAsync(Guid id, UpdateDetectionRuleRequest request)
    {
        var rule = await _db.DetectionRules
            .Include(r => r.RecommendedPlaybook)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (rule is null)
            return new RuleWriteResult(RuleWriteStatus.NotFound, null);

        // Limiar e janela só fazem sentido nas regras de contagem: obrigatórios nelas,
        // proibidos nas demais (para a tela não sugerir um ajuste que não tem efeito).
        if (UsesThresholdAndWindow(rule))
        {
            if (request.Threshold is null)
                return Invalid(nameof(request.Threshold), "threshold é obrigatório nesta regra.");
            if (request.TimeWindowMinutes is null)
                return Invalid(nameof(request.TimeWindowMinutes), "timeWindowMinutes é obrigatório nesta regra.");
        }
        else
        {
            if (request.Threshold is not null)
                return Invalid(nameof(request.Threshold), "Esta regra não usa threshold.");
            if (request.TimeWindowMinutes is not null)
                return Invalid(nameof(request.TimeWindowMinutes), "Esta regra não usa timeWindowMinutes.");
        }

        Playbook? playbook = null;
        if (request.RecommendedPlaybookId is Guid playbookId)
        {
            playbook = await _db.Playbooks.FindAsync(playbookId);
            if (playbook is null)
                return Invalid(nameof(request.RecommendedPlaybookId), "Playbook não encontrado.");
        }

        rule.Description = request.Description!.Trim();
        rule.Severity = Enum.Parse<Severity>(request.Severity!);
        rule.Enabled = request.Enabled!.Value;
        rule.Threshold = request.Threshold;
        rule.TimeWindowMinutes = request.TimeWindowMinutes;
        rule.RecommendedPlaybookId = playbook?.Id;
        rule.RecommendedPlaybook = playbook;
        rule.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new RuleWriteResult(RuleWriteStatus.Success, Map(rule));
    }

    // Uma regra sem classe de avaliação registrada é tratada como não-contagem: o
    // RuleEngine a ignora de qualquer forma.
    private bool UsesThresholdAndWindow(DetectionRule rule)
        => _rules.FirstOrDefault(r => r.EventType == rule.EventType)?.UsesThresholdAndWindow ?? false;

    private static RuleWriteResult Invalid(string field, string error)
        => new(RuleWriteStatus.Invalid, null, field, error);

    private DetectionRuleResponse Map(DetectionRule r) => new(
        r.Id,
        r.Name,
        r.Description,
        r.EventType.ToString(),
        r.Severity.ToString(),
        r.Threshold,
        r.TimeWindowMinutes,
        r.Enabled,
        UsesThresholdAndWindow(r),
        r.RecommendedPlaybookId,
        r.RecommendedPlaybook?.Title,
        r.CreatedAt,
        r.UpdatedAt);
}

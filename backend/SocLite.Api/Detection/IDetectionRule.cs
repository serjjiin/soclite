using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Lógica de avaliação de uma regra de detecção (ADR-002). Os parâmetros
/// (threshold, janela, severidade, playbook) vêm do registro <see cref="DetectionRule"/>
/// no banco; a lógica de avaliação fica aqui, no código.
/// </summary>
public interface IDetectionRule
{
    /// <summary>
    /// Tipo de evento que a regra observa. O <see cref="RuleEngine"/> usa isto para
    /// casar a classe de regra com o registro de configuração correspondente no banco.
    /// No MVP há, no máximo, uma classe de regra por <see cref="EventType"/>.
    /// </summary>
    EventType EventType { get; }

    /// <summary>
    /// Avalia o evento recém-persistido. Retorna um <see cref="Alert"/> candidato
    /// (com <c>DedupKey</c> preenchido) quando a condição da regra é satisfeita, ou
    /// <c>null</c> caso contrário. A supressão de duplicados e a persistência ficam
    /// a cargo do <see cref="RuleEngine"/>.
    /// </summary>
    Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default);
}

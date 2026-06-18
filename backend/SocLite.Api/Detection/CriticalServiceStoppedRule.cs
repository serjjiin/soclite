using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Regra 4 — Serviço crítico parado em ativo importante (docs/DETECTION_RULES.md).
///
/// Dispara quando chega um evento <c>ServiceStopped</c> cujo ativo associado tem
/// criticidade <c>High</c> ou <c>Critical</c>. Eventos sem ativo conhecido, ou em
/// ativos de baixa criticidade, não geram alerta (reduz ruído — coerente com o
/// playbook "ativo importante").
///
/// Granularidade da dedupKey: por ativo e, quando informado em <c>rawData.service</c>,
/// também por serviço. A parada de um serviço crítico é uma condição contínua até a
/// resolução, então um único alerta cobre repetições da mesma parada; incluir o nome
/// do serviço evita que a parada de um serviço distinto no mesmo ativo seja suprimida.
/// </summary>
public class CriticalServiceStoppedRule : IDetectionRule
{
    private readonly AppDbContext _db;

    public CriticalServiceStoppedRule(AppDbContext db) => _db = db;

    public EventType EventType => EventType.ServiceStopped;

    public async Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default)
    {
        // Sem ativo não há como avaliar a criticidade exigida pela regra.
        if (ev.AssetId is not { } assetId)
            return null;

        var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == assetId, ct);
        if (asset is null)
            return null;

        if (asset.Criticality is not (Criticality.High or Criticality.Critical))
            return null;

        var service = RawDataReader.TryGetString(ev.RawData, "service");
        var serviceSuffix = service is null ? string.Empty : $":service:{service.ToLowerInvariant()}";
        var serviceText = service is null ? string.Empty : $" do serviço '{service}'";

        return new Alert
        {
            RuleId = config.Id,
            RuleName = config.Name,
            Title = "Serviço crítico parado em ativo importante",
            Description =
                $"Parada de serviço (ServiceStopped){serviceText} no ativo '{asset.Name}' " +
                $"(criticidade {asset.Criticality}).",
            Severity = config.Severity,
            Status = AlertStatus.Open,
            DedupKey = $"rule:{config.Id}:asset:{assetId}{serviceSuffix}",
            AssetId = assetId,
            Username = ev.Username,
            SourceIp = ev.SourceIp,
            RecommendedPlaybookId = config.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };
    }
}

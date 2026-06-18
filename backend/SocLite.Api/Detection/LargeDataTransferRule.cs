using SocLite.Api.Domain;

namespace SocLite.Api.Detection;

/// <summary>
/// Regra 7 — Transferência incomum de grande volume de dados (docs/DETECTION_RULES.md).
///
/// Dispara sempre que chega um evento <c>LargeDataTransfer</c>. Evento discreto: cada
/// transferência é um possível indício de exfiltração distinto, então a <c>dedupKey</c>
/// inclui o id do evento (um alerta por ocorrência, sem supressão entre transferências).
///
/// Se o <c>rawData</c> trouxer um campo textual <c>destination</c>, ele é citado na
/// descrição; nenhum esquema de rawData é obrigatório (ADR-005), então a ausência do
/// campo apenas mantém a descrição genérica.
/// </summary>
public class LargeDataTransferRule : IDetectionRule
{
    public EventType EventType => EventType.LargeDataTransfer;

    public Task<Alert?> EvaluateAsync(SecurityEvent ev, DetectionRule config, CancellationToken ct = default)
    {
        var destination = RawDataReader.TryGetString(ev.RawData, "destination");
        var destinationText = destination is null ? string.Empty : $" para '{destination}'";

        var alert = new Alert
        {
            RuleId = config.Id,
            RuleName = config.Name,
            Title = "Transferência incomum de grande volume de dados",
            Description =
                $"Transferência incomum de grande volume de dados (LargeDataTransfer){destinationText}. " +
                "Investigar possível exfiltração conforme o playbook recomendado.",
            Severity = config.Severity,
            Status = AlertStatus.Open,
            DedupKey = $"rule:{config.Id}:event:{ev.Id}",
            AssetId = ev.AssetId,
            Username = ev.Username,
            SourceIp = ev.SourceIp,
            RecommendedPlaybookId = config.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };

        return Task.FromResult<Alert?>(alert);
    }
}

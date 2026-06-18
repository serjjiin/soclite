using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

/// <summary>
/// Testes da Regra 4 (serviço crítico parado). Dispara apenas para ativos de
/// criticidade High/Critical (docs/DETECTION_RULES.md); a dedupKey é por ativo e,
/// quando informado, por serviço (rawData.service).
/// </summary>
public class CriticalServiceStoppedRuleTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Fires_ForHighCriticalityAsset()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.ServiceStopped, Severity.High);
        var asset = TestDb.AddAsset(db, Criticality.High);
        var ev = TestDb.AddEvent(db, EventType.ServiceStopped, Base, assetId: asset.Id);

        var alert = await new CriticalServiceStoppedRule(db).EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.High, alert!.Severity);
        Assert.Equal($"rule:{rule.Id}:asset:{asset.Id}", alert.DedupKey);
    }

    [Fact]
    public async Task Fires_ForCriticalAsset_WithServiceInDedupKey()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.ServiceStopped, Severity.High);
        var asset = TestDb.AddAsset(db, Criticality.Critical);
        var ev = TestDb.AddEvent(db, EventType.ServiceStopped, Base,
            assetId: asset.Id, rawData: "{\"service\":\"PostgreSQL\"}");

        var alert = await new CriticalServiceStoppedRule(db).EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal($"rule:{rule.Id}:asset:{asset.Id}:service:postgresql", alert!.DedupKey);
        Assert.Contains("PostgreSQL", alert.Description);
    }

    [Fact]
    public async Task DoesNotFire_ForLowCriticalityAsset()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.ServiceStopped, Severity.High);
        var asset = TestDb.AddAsset(db, Criticality.Medium);
        var ev = TestDb.AddEvent(db, EventType.ServiceStopped, Base, assetId: asset.Id);

        var alert = await new CriticalServiceStoppedRule(db).EvaluateAsync(ev, rule);

        Assert.Null(alert);
    }

    [Fact]
    public async Task DoesNotFire_WhenAssetUnknown()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.ServiceStopped, Severity.High);
        var ev = TestDb.AddEvent(db, EventType.ServiceStopped, Base, assetId: null);

        var alert = await new CriticalServiceStoppedRule(db).EvaluateAsync(ev, rule);

        Assert.Null(alert);
    }
}

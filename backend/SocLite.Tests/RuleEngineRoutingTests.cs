using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

/// <summary>
/// Testes de integração do <see cref="RuleEngine"/> com todas as Regras 1–7
/// registradas: roteamento por EventType, respeito a Enabled e supressão por
/// dedupKey/status (incluindo reabertura após Resolved).
/// </summary>
public class RuleEngineRoutingTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private static RuleEngine NewEngine(AppDbContext db)
    {
        var policy = new BusinessHoursPolicy(SaoPaulo, new TimeOnly(8, 0), new TimeOnly(18, 0));
        return new RuleEngine(db, new IDetectionRule[]
        {
            new MultipleFailedLoginsRule(db),
            new AdminLoginAfterHoursRule(policy),
            new PrivilegedUserCreatedRule(),
            new CriticalServiceStoppedRule(db),
            new RepeatedAccessDeniedRule(db),
            new MalwareDetectedRule(),
            new LargeDataTransferRule(),
        });
    }

    [Fact]
    public async Task MalwareEvent_RoutesToMalwareRule_CreatesOneAlert()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical, name: "Malware detectado");
        var engine = NewEngine(db);

        var ev = TestDb.AddEvent(db, EventType.MalwareDetected, Base, sourceIp: "10.0.0.5");
        var created = await engine.EvaluateAsync(ev);

        Assert.Equal(1, created);
        var alert = Assert.Single(db.Alerts);
        Assert.Equal(rule.Id, alert.RuleId);
        Assert.Equal("Malware detectado", alert.RuleName);
    }

    [Fact]
    public async Task EventTypeWithoutMatchingRuleConfig_CreatesNoAlert()
    {
        using var db = TestDb.NewContext();
        // Apenas a regra de malware existe; um evento LoginSuccess não casa nenhuma.
        TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);
        var engine = NewEngine(db);

        var ev = TestDb.AddEvent(db, EventType.LoginSuccess, Base, username: "admin");
        var created = await engine.EvaluateAsync(ev);

        Assert.Equal(0, created);
        Assert.Empty(db.Alerts);
    }

    [Fact]
    public async Task DisabledRule_DoesNotFire()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical, enabled: false);
        var engine = NewEngine(db);

        var ev = TestDb.AddEvent(db, EventType.MalwareDetected, Base);
        var created = await engine.EvaluateAsync(ev);

        Assert.Equal(0, created);
        Assert.Empty(db.Alerts);
    }

    [Fact]
    public async Task ServiceStopped_SuppressesWhileActive_ButReopensAfterResolved()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.ServiceStopped, Severity.High);
        var asset = TestDb.AddAsset(db, Criticality.Critical);
        var engine = NewEngine(db);
        var dedupKey = $"rule:{rule.Id}:asset:{asset.Id}";

        // 1ª parada: cria alerta.
        var first = TestDb.AddEvent(db, EventType.ServiceStopped, Base, assetId: asset.Id);
        Assert.Equal(1, await engine.EvaluateAsync(first));

        // 2ª parada com alerta ainda Open: suprimida.
        var second = TestDb.AddEvent(db, EventType.ServiceStopped, Base.AddMinutes(1), assetId: asset.Id);
        Assert.Equal(0, await engine.EvaluateAsync(second));
        Assert.Single(db.Alerts);

        // Analista resolve o alerta.
        var open = db.Alerts.Single(a => a.DedupKey == dedupKey);
        open.Status = AlertStatus.Resolved;
        db.SaveChanges();

        // 3ª parada após resolução: cria um novo alerta (mesma dedupKey).
        var third = TestDb.AddEvent(db, EventType.ServiceStopped, Base.AddMinutes(2), assetId: asset.Id);
        Assert.Equal(1, await engine.EvaluateAsync(third));
        Assert.Equal(2, db.Alerts.Count());
    }

    [Fact]
    public async Task MalwareEvents_AreNeverSuppressed_EachGetsAnAlert()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);
        var engine = NewEngine(db);

        var created = 0;
        for (var i = 0; i < 3; i++)
        {
            var ev = TestDb.AddEvent(db, EventType.MalwareDetected, Base.AddMinutes(i), sourceIp: "10.0.0.5");
            created += await engine.EvaluateAsync(ev);
        }

        Assert.Equal(3, created); // dedupKey por evento → sem supressão indevida
        Assert.Equal(3, db.Alerts.Count());
    }
}

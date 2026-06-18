using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

/// <summary>
/// Testes das regras de evento discreto: Regra 3 (usuário privilegiado), Regra 6
/// (malware) e Regra 7 (transferência de dados). Todas disparam sempre que o evento
/// chega e usam o id do evento na dedupKey (nunca suprimem ocorrências distintas).
/// </summary>
public class SingleEventRulesTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task PrivilegedUserCreated_Fires_WithEventScopedDedupKey()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminUserCreated, Severity.Critical);
        var ev = TestDb.AddEvent(db, EventType.AdminUserCreated, Base, username: "novo-admin");

        var alert = await new PrivilegedUserCreatedRule().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.Critical, alert!.Severity);
        Assert.Equal(AlertStatus.Open, alert.Status);
        Assert.Equal($"rule:{rule.Id}:event:{ev.Id}", alert.DedupKey);
        Assert.Contains("novo-admin", alert.Description);
    }

    [Fact]
    public async Task PrivilegedUserCreated_Fires_EvenWithoutUsername()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminUserCreated, Severity.Critical);
        var ev = TestDb.AddEvent(db, EventType.AdminUserCreated, Base, username: null);

        var alert = await new PrivilegedUserCreatedRule().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Null(alert!.Username);
    }

    [Fact]
    public async Task MalwareDetected_Fires_Critical()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);
        var ev = TestDb.AddEvent(db, EventType.MalwareDetected, Base, sourceIp: "10.0.0.5");

        var alert = await new MalwareDetectedRule().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.Critical, alert!.Severity);
        Assert.Equal($"rule:{rule.Id}:event:{ev.Id}", alert.DedupKey);
    }

    [Fact]
    public async Task LargeDataTransfer_Fires_High_AndUsesRawDataDestination()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.LargeDataTransfer, Severity.High);
        var ev = TestDb.AddEvent(db, EventType.LargeDataTransfer, Base,
            username: "user1", rawData: "{\"destination\":\"203.0.113.9\"}");

        var alert = await new LargeDataTransferRule().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.High, alert!.Severity);
        Assert.Equal($"rule:{rule.Id}:event:{ev.Id}", alert.DedupKey);
        Assert.Contains("203.0.113.9", alert.Description);
    }

    [Fact]
    public async Task LargeDataTransfer_Fires_EvenWithInvalidRawData()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.LargeDataTransfer, Severity.High);
        var ev = TestDb.AddEvent(db, EventType.LargeDataTransfer, Base, rawData: "not-json");

        var alert = await new LargeDataTransferRule().EvaluateAsync(ev, rule);

        Assert.NotNull(alert); // rawData inválido é tratado como ausência do campo
    }
}

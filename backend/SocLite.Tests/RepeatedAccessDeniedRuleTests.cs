using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

/// <summary>
/// Testes da Regra 5 (acesso negado repetido): limite > 10 em 15 minutos, agrupando
/// por username (preferencial) ou sourceIp (fallback).
/// </summary>
public class RepeatedAccessDeniedRuleTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    private static DetectionRule SeedRule(AppDbContext db) =>
        TestDb.SeedRule(db, EventType.AccessDenied, Severity.Medium, threshold: 10, windowMinutes: 15);

    [Fact]
    public async Task DoesNotFire_OnTenthDenial()
    {
        using var db = TestDb.NewContext();
        var rule = SeedRule(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 10; i++)
            trigger = TestDb.AddEvent(db, EventType.AccessDenied, Base.AddSeconds(i), username: "bob");

        var alert = await new RepeatedAccessDeniedRule(db).EvaluateAsync(trigger, rule);

        Assert.Null(alert);
    }

    [Fact]
    public async Task Fires_OnEleventhDenial_ByUsername()
    {
        using var db = TestDb.NewContext();
        var rule = SeedRule(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 11; i++)
            trigger = TestDb.AddEvent(db, EventType.AccessDenied, Base.AddSeconds(i), username: "Bob");

        var alert = await new RepeatedAccessDeniedRule(db).EvaluateAsync(trigger, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.Medium, alert!.Severity);
        Assert.Equal($"rule:{rule.Id}:user:bob", alert.DedupKey);
    }

    [Fact]
    public async Task Fires_BySourceIp_WhenUsernameEmpty()
    {
        using var db = TestDb.NewContext();
        var rule = SeedRule(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 11; i++)
            trigger = TestDb.AddEvent(db, EventType.AccessDenied, Base.AddSeconds(i), username: null, sourceIp: "10.0.0.7");

        var alert = await new RepeatedAccessDeniedRule(db).EvaluateAsync(trigger, rule);

        Assert.NotNull(alert);
        Assert.Equal($"rule:{rule.Id}:ip:10.0.0.7", alert!.DedupKey);
    }

    [Fact]
    public async Task DoesNotFire_WhenNoUsernameNorIp()
    {
        using var db = TestDb.NewContext();
        var rule = SeedRule(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 11; i++)
            trigger = TestDb.AddEvent(db, EventType.AccessDenied, Base.AddSeconds(i), username: null, sourceIp: null);

        var alert = await new RepeatedAccessDeniedRule(db).EvaluateAsync(trigger, rule);

        Assert.Null(alert);
    }

    [Fact]
    public async Task DoesNotCount_DenialsOutsideTheWindow()
    {
        using var db = TestDb.NewContext();
        var rule = SeedRule(db);

        // 11 negações antigas, fora da janela de 15 minutos.
        for (var i = 0; i < 11; i++)
            TestDb.AddEvent(db, EventType.AccessDenied, Base.AddMinutes(-30).AddSeconds(i), username: "bob");
        var trigger = TestDb.AddEvent(db, EventType.AccessDenied, Base, username: "bob");

        var alert = await new RepeatedAccessDeniedRule(db).EvaluateAsync(trigger, rule);

        Assert.Null(alert); // apenas 1 dentro da janela
    }
}

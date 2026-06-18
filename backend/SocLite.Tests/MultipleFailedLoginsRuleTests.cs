using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

public class MultipleFailedLoginsRuleTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task DoesNotFire_BeforeSixthFailure()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 5; i++)
            trigger = TestDb.AddLoginFailed(db, "admin", Base.AddSeconds(i));

        var sut = new MultipleFailedLoginsRule(db);
        var alert = await sut.EvaluateAsync(trigger, rule);

        Assert.Null(alert);
    }

    [Fact]
    public async Task Fires_OnSixthFailure_WithHighSeverityAndDedupKey()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 6; i++)
            trigger = TestDb.AddLoginFailed(db, "Admin", Base.AddSeconds(i)); // case-insensitive

        var sut = new MultipleFailedLoginsRule(db);
        var alert = await sut.EvaluateAsync(trigger, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.High, alert!.Severity);
        Assert.Equal(AlertStatus.Open, alert.Status);
        Assert.Equal($"rule:{rule.Id}:username:admin", alert.DedupKey);
        Assert.Equal(rule.Id, alert.RuleId);
        Assert.Equal(rule.Name, alert.RuleName);
        Assert.Contains("Admin", alert.Title);
    }

    [Fact]
    public async Task DoesNotFire_WhenUsernameEmpty()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 6; i++)
            trigger = TestDb.AddLoginFailed(db, "", Base.AddSeconds(i));

        var sut = new MultipleFailedLoginsRule(db);
        var alert = await sut.EvaluateAsync(trigger, rule);

        Assert.Null(alert);
    }

    [Fact]
    public async Task DoesNotCount_FailuresOutsideTheWindow()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);

        // 5 falhas antigas, fora da janela de 10 minutos.
        for (var i = 0; i < 5; i++)
            TestDb.AddLoginFailed(db, "admin", Base.AddMinutes(-20).AddSeconds(i));
        // 1 falha atual.
        var trigger = TestDb.AddLoginFailed(db, "admin", Base);

        var sut = new MultipleFailedLoginsRule(db);
        var alert = await sut.EvaluateAsync(trigger, rule);

        Assert.Null(alert); // apenas 1 dentro da janela
    }
}

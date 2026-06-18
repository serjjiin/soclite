using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

/// <summary>
/// Testes da Regra 2 (login administrativo fora do horário comercial) e da
/// <see cref="BusinessHoursPolicy"/>. O fuso de negócio usado é America/Sao_Paulo
/// (UTC-3, sem horário de verão desde 2019), então 12:00 local = 15:00 UTC.
/// </summary>
public class AdminLoginAfterHoursRuleTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private static BusinessHoursPolicy Policy() =>
        new(SaoPaulo, new TimeOnly(8, 0), new TimeOnly(18, 0));

    private static AdminLoginAfterHoursRule Sut() => new(Policy());

    // 2026-06-16 é terça-feira; 2026-06-20 é sábado.
    private static DateTime Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    [Fact]
    public async Task DoesNotFire_DuringBusinessHours()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminLogin, Severity.High);
        // Terça 12:00 local = 15:00 UTC → dentro do expediente.
        var ev = TestDb.AddEvent(db, EventType.AdminLogin, Utc(2026, 6, 16, 15, 0), username: "admin");

        var alert = await Sut().EvaluateAsync(ev, rule);

        Assert.Null(alert);
    }

    [Fact]
    public async Task Fires_BeforeOpeningHour()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminLogin, Severity.High);
        // Terça 06:00 local = 09:00 UTC → antes das 08:00.
        var ev = TestDb.AddEvent(db, EventType.AdminLogin, Utc(2026, 6, 16, 9, 0), username: "Admin");

        var alert = await Sut().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal(Severity.High, alert!.Severity);
        Assert.Equal(AlertStatus.Open, alert.Status);
        // dedupKey por usuário (normalizado) + data local.
        Assert.Equal($"rule:{rule.Id}:user:admin:date:2026-06-16", alert.DedupKey);
    }

    [Fact]
    public async Task Fires_AtOrAfterClosingHour()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminLogin, Severity.High);
        // Terça 18:00 local = 21:00 UTC → fim do expediente é exclusivo (18:00 já é fora).
        var ev = TestDb.AddEvent(db, EventType.AdminLogin, Utc(2026, 6, 16, 21, 0), username: "admin");

        var alert = await Sut().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
    }

    [Fact]
    public async Task Fires_OnWeekend_EvenDuringDaytime()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminLogin, Severity.High);
        // Sábado 12:00 local = 15:00 UTC → fim de semana é sempre fora.
        var ev = TestDb.AddEvent(db, EventType.AdminLogin, Utc(2026, 6, 20, 15, 0), username: "admin");

        var alert = await Sut().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal($"rule:{rule.Id}:user:admin:date:2026-06-20", alert!.DedupKey);
    }

    [Fact]
    public async Task UsesSourceIp_WhenUsernameEmpty()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.AdminLogin, Severity.High);
        var ev = TestDb.AddEvent(db, EventType.AdminLogin, Utc(2026, 6, 16, 9, 0), username: null, sourceIp: "10.0.0.9");

        var alert = await Sut().EvaluateAsync(ev, rule);

        Assert.NotNull(alert);
        Assert.Equal($"rule:{rule.Id}:ip:10.0.0.9:date:2026-06-16", alert!.DedupKey);
    }

    [Fact]
    public void Policy_FallsBackToUtc_OnInvalidTimezone()
    {
        var policy = BusinessHoursPolicy.FromEnvironment("Fuso/Inexistente");
        Assert.Equal(TimeZoneInfo.Utc, policy.TimeZone);
    }
}

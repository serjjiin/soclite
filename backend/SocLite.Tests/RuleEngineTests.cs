using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Domain;
using Xunit;

namespace SocLite.Tests;

public class RuleEngineTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    private static RuleEngine NewEngine(AppDbContext db) =>
        new(db, new IDetectionRule[] { new MultipleFailedLoginsRule(db) });

    [Fact]
    public async Task CreatesSingleAlert_OnSixth_AndSuppressesSeventh()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule1(db);
        var engine = NewEngine(db);

        var created = 0;
        for (var i = 0; i < 6; i++)
        {
            var ev = TestDb.AddLoginFailed(db, "admin", Base.AddSeconds(i));
            created += await engine.EvaluateAsync(ev);
        }

        // Exatamente um alerta foi criado ao longo das 6 falhas (na 6ª).
        Assert.Equal(1, created);

        // 7ª falha dentro da janela: suprimida (já há alerta ativo com a mesma dedupKey).
        var seventh = TestDb.AddLoginFailed(db, "admin", Base.AddSeconds(7));
        var afterSeventh = await engine.EvaluateAsync(seventh);

        Assert.Equal(0, afterSeventh);
        Assert.Single(db.Alerts);
    }

    [Fact]
    public async Task NonLoginFailedEvent_CreatesNoAlert()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule1(db);
        var engine = NewEngine(db);

        var ev = new SecurityEvent
        {
            Id = Guid.NewGuid(),
            EventType = EventType.LoginSuccess,
            Username = "admin",
            Severity = Severity.Low,
            Message = "Login OK",
            OccurredAt = Base,
            CreatedAt = DateTime.UtcNow
        };
        db.SecurityEvents.Add(ev);
        db.SaveChanges();

        var created = await engine.EvaluateAsync(ev);

        Assert.Equal(0, created);
        Assert.Empty(db.Alerts);
    }

    [Fact]
    public async Task DisabledRule_DoesNotFire()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        rule.Enabled = false;
        db.SaveChanges();
        var engine = NewEngine(db);

        SecurityEvent trigger = null!;
        for (var i = 0; i < 6; i++)
            trigger = TestDb.AddLoginFailed(db, "admin", Base.AddSeconds(i));

        var created = await engine.EvaluateAsync(trigger);

        Assert.Equal(0, created);
        Assert.Empty(db.Alerts);
    }

    [Fact]
    public async Task SuppressionIsPerUsername_DifferentUsersEachGetAnAlert()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule1(db);
        var engine = NewEngine(db);

        var created = 0;
        foreach (var user in new[] { "alice", "bob" })
            for (var i = 0; i < 6; i++)
            {
                var ev = TestDb.AddLoginFailed(db, user, Base.AddSeconds(i));
                created += await engine.EvaluateAsync(ev);
            }

        Assert.Equal(2, created); // um alerta por usuário
        Assert.Equal(2, db.Alerts.Count());
    }
}

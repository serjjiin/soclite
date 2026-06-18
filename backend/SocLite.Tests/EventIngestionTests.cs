using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Dtos;
using SocLite.Api.Services;
using Xunit;

namespace SocLite.Tests;

/// <summary>
/// Testa o caminho completo da ingestão (EventService → RuleEngine), garantindo
/// que os eventos são persistidos mesmo quando o alerta é suprimido.
/// </summary>
public class EventIngestionTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    private static EventService NewService(AppDbContext db) =>
        new(db, new RuleEngine(db, new IDetectionRule[] { new MultipleFailedLoginsRule(db) }));

    private static CreateSecurityEventRequest LoginFailedAt(DateTime at) =>
        new(
            AssetId: null,
            EventType: "LoginFailed",
            Username: "admin",
            SourceIp: "10.0.0.1",
            Severity: "Medium",
            Message: "Falha de login para usuário admin",
            RawData: null,
            OccurredAt: at);

    [Fact]
    public async Task SixthCreatesAlert_SeventhSuppressed_AllEventsPersisted()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule1(db);
        var service = NewService(db);

        var results = new List<EventWriteResult>();
        for (var i = 0; i < 7; i++)
            results.Add(await service.CreateAsync(LoginFailedAt(Base.AddSeconds(i))));

        // Todos os 7 eventos foram persistidos, independentemente dos alertas.
        Assert.Equal(7, db.SecurityEvents.Count());

        // Exatamente um alerta no total: criado na 6ª, suprimido na 7ª.
        Assert.Equal(1, results.Sum(r => r.AlertsCreated));
        Assert.Single(db.Alerts);
        Assert.Equal(1, results[5].AlertsCreated);
        Assert.Equal(0, results[6].AlertsCreated);
    }
}

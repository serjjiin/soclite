using SocLite.Api.Domain;
using SocLite.Api.Services;
using Xunit;

namespace SocLite.Tests;

public class DashboardServiceTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Summary_CountsAlertsByStatusAndSeverity()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        TestDb.AddAlert(db, rule, "a", Severity.High, AlertStatus.Open);
        TestDb.AddAlert(db, rule, "b", Severity.Critical, AlertStatus.Open);
        TestDb.AddAlert(db, rule, "c", Severity.High, AlertStatus.Resolved);
        // 6 eventos de login para gerar histórico de eventos.
        for (var i = 0; i < 6; i++)
            TestDb.AddLoginFailed(db, "a", Base.AddSeconds(i));

        var service = new DashboardService(db);
        var summary = await service.GetSummaryAsync();

        Assert.Equal(3, summary.TotalAlerts);
        Assert.Equal(2, summary.OpenAlerts);
        Assert.Equal(1, summary.ResolvedAlerts);
        Assert.Equal(1, summary.CriticalAlerts);
        Assert.Equal(2, summary.HighAlerts);
        Assert.Equal(6, summary.TotalEvents);

        // Dicionários trazem todas as chaves dos enums.
        Assert.Equal(5, summary.AlertsByStatus.Count);
        Assert.Equal(4, summary.AlertsBySeverity.Count);
        Assert.Equal(2, summary.AlertsByStatus["Open"]);
        Assert.Equal(0, summary.AlertsByStatus["Contained"]);
    }

    [Fact]
    public async Task Summary_LatestAlerts_IsCappedAtFive_MostRecentFirst()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        for (var i = 0; i < 7; i++)
            TestDb.AddAlert(db, rule, $"user{i}", createdAt: Base.AddMinutes(i));

        var service = new DashboardService(db);
        var summary = await service.GetSummaryAsync();

        Assert.Equal(5, summary.LatestAlerts.Count);
        // O mais recente (user6) vem primeiro.
        Assert.Equal("user6", summary.LatestAlerts[0].Username);
    }

    [Fact]
    public async Task Summary_EmptyDatabase_ReturnsZeros()
    {
        using var db = TestDb.NewContext();
        var service = new DashboardService(db);

        var summary = await service.GetSummaryAsync();

        Assert.Equal(0, summary.TotalAlerts);
        Assert.Equal(0, summary.TotalEvents);
        Assert.Empty(summary.LatestAlerts);
        Assert.Equal(0, summary.AlertsBySeverity["Critical"]);
    }
}

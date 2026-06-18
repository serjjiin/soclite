using SocLite.Api.Domain;
using SocLite.Api.Services;
using Xunit;

namespace SocLite.Tests;

public class AlertServiceTests
{
    [Fact]
    public async Task UpdateStatus_ToResolved_SetsClosedAt()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        var alert = TestDb.AddAlert(db, rule, "admin");
        var service = new AlertService(db);

        var result = await service.UpdateStatusAsync(alert.Id, AlertStatus.Resolved);

        Assert.Equal(AlertWriteStatus.Success, result.Status);
        Assert.Equal("Resolved", result.Alert!.Status);
        Assert.NotNull(result.Alert.ClosedAt);
    }

    [Fact]
    public async Task UpdateStatus_ToFalsePositive_SetsClosedAt()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        var alert = TestDb.AddAlert(db, rule, "admin");
        var service = new AlertService(db);

        var result = await service.UpdateStatusAsync(alert.Id, AlertStatus.FalsePositive);

        Assert.NotNull(result.Alert!.ClosedAt);
    }

    [Fact]
    public async Task UpdateStatus_BackToOpen_ClearsClosedAt()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        var alert = TestDb.AddAlert(db, rule, "admin");
        var service = new AlertService(db);

        await service.UpdateStatusAsync(alert.Id, AlertStatus.Resolved);
        var reopened = await service.UpdateStatusAsync(alert.Id, AlertStatus.Open);

        Assert.Equal("Open", reopened.Alert!.Status);
        Assert.Null(reopened.Alert.ClosedAt);
    }

    [Fact]
    public async Task UpdateStatus_ClosedToClosed_PreservesOriginalClosedAt()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        var alert = TestDb.AddAlert(db, rule, "admin");
        var service = new AlertService(db);

        var first = await service.UpdateStatusAsync(alert.Id, AlertStatus.Resolved);
        var firstClosedAt = first.Alert!.ClosedAt;
        var second = await service.UpdateStatusAsync(alert.Id, AlertStatus.FalsePositive);

        Assert.Equal(firstClosedAt, second.Alert!.ClosedAt);
    }

    [Fact]
    public async Task UpdateStatus_NotFound_ReturnsNotFound()
    {
        using var db = TestDb.NewContext();
        var service = new AlertService(db);

        var result = await service.UpdateStatusAsync(Guid.NewGuid(), AlertStatus.InAnalysis);

        Assert.Equal(AlertWriteStatus.NotFound, result.Status);
        Assert.Null(result.Alert);
    }

    [Fact]
    public async Task GetAll_FiltersByStatusAndSeverity()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        TestDb.AddAlert(db, rule, "a", Severity.High, AlertStatus.Open);
        TestDb.AddAlert(db, rule, "b", Severity.Critical, AlertStatus.Open);
        TestDb.AddAlert(db, rule, "c", Severity.High, AlertStatus.Resolved);
        var service = new AlertService(db);

        var open = await service.GetAllAsync(AlertStatus.Open, null, 50);
        Assert.Equal(2, open.Count);

        var highOpen = await service.GetAllAsync(AlertStatus.Open, Severity.High, 50);
        Assert.Single(highOpen);
        Assert.Equal("High", highOpen[0].Severity);
        Assert.Equal("Open", highOpen[0].Status);
    }

    [Fact]
    public async Task GetAll_OrdersByMostRecent_AndAppliesLimit()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        var baseTime = new DateTime(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);
        TestDb.AddAlert(db, rule, "old", createdAt: baseTime);
        TestDb.AddAlert(db, rule, "new", createdAt: baseTime.AddMinutes(5));
        var service = new AlertService(db);

        var all = await service.GetAllAsync(null, null, 50);
        Assert.Equal("Múltiplas falhas de login para o usuário new", all[0].Title);

        var limited = await service.GetAllAsync(null, null, 1);
        Assert.Single(limited);
    }
}

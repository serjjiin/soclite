using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;
using SocLite.Api.Services;
using SocLite.Api.Validators;
using Xunit;

namespace SocLite.Tests;

/// <summary>Gestão de regras pela UI (Tarefa 12): RuleService e validador do PUT.</summary>
public class RuleServiceTests
{
    private static readonly DateTime Base = new(2026, 6, 18, 12, 0, 0, DateTimeKind.Utc);

    // Uma regra de contagem (Regra 1) e uma de evento único (Regra 6).
    private static IDetectionRule[] Rules(AppDbContext db) =>
        new IDetectionRule[] { new MultipleFailedLoginsRule(db), new MalwareDetectedRule() };

    private static RuleService NewService(AppDbContext db) => new(db, Rules(db));

    private static RuleEngine NewEngine(AppDbContext db) => new(db, Rules(db));

    private static Playbook AddPlaybook(AppDbContext db, string key = "malware-detected")
    {
        var playbook = new Playbook
        {
            Id = Guid.NewGuid(),
            Key = key,
            Title = "Malware detected",
            Description = "Conter possível infecção por malware.",
            Steps = new List<string> { "Isolar o ativo." },
            CreatedAt = DateTime.UtcNow
        };
        db.Playbooks.Add(playbook);
        db.SaveChanges();
        return playbook;
    }

    private static UpdateDetectionRuleRequest Request(
        string severity = "High",
        bool enabled = true,
        int? threshold = null,
        int? window = null,
        Guid? playbookId = null,
        string description = "Descrição ajustada.")
        => new(description, severity, enabled, threshold, window, playbookId);

    [Fact]
    public async Task GetAll_FlagsOnlyCountRulesAsUsingThresholdAndWindow()
    {
        using var db = TestDb.NewContext();
        TestDb.SeedRule1(db);
        TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);

        var rules = await NewService(db).GetAllAsync();

        Assert.Equal(2, rules.Count);
        Assert.True(rules.Single(r => r.EventType == "LoginFailed").UsesThresholdAndWindow);
        Assert.False(rules.Single(r => r.EventType == "MalwareDetected").UsesThresholdAndWindow);
    }

    [Fact]
    public async Task Update_CountRule_ChangesParametersAndSetsUpdatedAt()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        Assert.Null(rule.UpdatedAt);

        var result = await NewService(db).UpdateAsync(
            rule.Id, Request(severity: "Critical", enabled: false, threshold: 3, window: 30));

        Assert.Equal(RuleWriteStatus.Success, result.Status);
        Assert.Equal("Critical", result.Rule!.Severity);
        Assert.False(result.Rule.Enabled);
        Assert.Equal(3, result.Rule.Threshold);
        Assert.Equal(30, result.Rule.TimeWindowMinutes);
        Assert.Equal("Descrição ajustada.", result.Rule.Description);
        Assert.NotNull(result.Rule.UpdatedAt);

        // Nome e tipo de evento não mudam: o seed e o RuleEngine dependem deles.
        Assert.Equal("Múltiplas falhas de login", result.Rule.Name);
        Assert.Equal("LoginFailed", result.Rule.EventType);
    }

    [Fact]
    public async Task Update_CountRuleWithoutThreshold_IsInvalid()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);

        var result = await NewService(db).UpdateAsync(rule.Id, Request(threshold: null, window: 10));

        Assert.Equal(RuleWriteStatus.Invalid, result.Status);
        Assert.Equal("Threshold", result.Field);
        Assert.Equal(5, db.DetectionRules.Single().Threshold); // nada foi gravado
    }

    [Fact]
    public async Task Update_SingleEventRuleWithThreshold_IsInvalid()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);

        var result = await NewService(db).UpdateAsync(rule.Id, Request(threshold: 3));

        Assert.Equal(RuleWriteStatus.Invalid, result.Status);
        Assert.Equal("Threshold", result.Field);
    }

    [Fact]
    public async Task Update_SetsAndClearsRecommendedPlaybook()
    {
        using var db = TestDb.NewContext();
        var playbook = AddPlaybook(db);
        var rule = TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);
        var service = NewService(db);

        var set = await service.UpdateAsync(rule.Id, Request(playbookId: playbook.Id));
        Assert.Equal(playbook.Id, set.Rule!.RecommendedPlaybookId);
        Assert.Equal("Malware detected", set.Rule.RecommendedPlaybookTitle);

        var cleared = await service.UpdateAsync(rule.Id, Request(playbookId: null));
        Assert.Null(cleared.Rule!.RecommendedPlaybookId);
        Assert.Null(cleared.Rule.RecommendedPlaybookTitle);
    }

    [Fact]
    public async Task Update_UnknownPlaybook_IsInvalid()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);

        var result = await NewService(db).UpdateAsync(rule.Id, Request(playbookId: Guid.NewGuid()));

        Assert.Equal(RuleWriteStatus.Invalid, result.Status);
        Assert.Equal("RecommendedPlaybookId", result.Field);
    }

    [Fact]
    public async Task Update_UnknownRule_IsNotFound()
    {
        using var db = TestDb.NewContext();

        var result = await NewService(db).UpdateAsync(Guid.NewGuid(), Request());

        Assert.Equal(RuleWriteStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task LoweredThreshold_TakesEffectOnNextEvent()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule1(db);
        await NewService(db).UpdateAsync(rule.Id, Request(threshold: 2, window: 10));
        var engine = NewEngine(db);

        // Com limiar 2 ("mais de 2"), o alerta nasce na 3ª falha, e não mais na 6ª.
        var created = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            var ev = TestDb.AddLoginFailed(db, "admin", Base.AddSeconds(i));
            created.Add(await engine.EvaluateAsync(ev));
        }

        Assert.Equal(new[] { 0, 0, 1 }, created);
        Assert.Equal(Severity.High, db.Alerts.Single().Severity);
    }

    [Fact]
    public async Task DisabledRule_StopsCreatingAlerts()
    {
        using var db = TestDb.NewContext();
        var rule = TestDb.SeedRule(db, EventType.MalwareDetected, Severity.Critical);
        await NewService(db).UpdateAsync(rule.Id, Request(severity: "Critical", enabled: false));

        var ev = TestDb.AddEvent(db, EventType.MalwareDetected, Base, username: "pc-01");
        var created = await NewEngine(db).EvaluateAsync(ev);

        Assert.Equal(0, created);
        Assert.Empty(db.Alerts);
    }

    [Theory]
    [InlineData(0, 10, "Threshold")]
    [InlineData(1001, 10, "Threshold")]
    [InlineData(5, 0, "TimeWindowMinutes")]
    [InlineData(5, 1441, "TimeWindowMinutes")]
    public void Validator_RejectsOutOfRangeParameters(int threshold, int window, string field)
    {
        var result = new UpdateDetectionRuleRequestValidator()
            .Validate(Request(threshold: threshold, window: window));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == field);
    }

    [Fact]
    public void Validator_RejectsMissingFields()
    {
        var result = new UpdateDetectionRuleRequestValidator()
            .Validate(new UpdateDetectionRuleRequest(" ", "Urgent", null, null, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Description");
        Assert.Contains(result.Errors, e => e.PropertyName == "Severity");
        Assert.Contains(result.Errors, e => e.PropertyName == "Enabled");
    }

    [Fact]
    public void Validator_AcceptsValidRequest()
    {
        var result = new UpdateDetectionRuleRequestValidator()
            .Validate(Request(threshold: 1000, window: 1440));

        Assert.True(result.IsValid);
    }
}

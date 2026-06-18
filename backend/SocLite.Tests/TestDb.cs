using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;

namespace SocLite.Tests;

/// <summary>
/// Helpers de teste: cria um <see cref="AppDbContext"/> em memória isolado por
/// teste e semeia os dados mínimos (Regra 1 e eventos de falha de login).
/// </summary>
internal static class TestDb
{
    public static AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"soclite-tests-{Guid.NewGuid()}")
            .Options);

    /// <summary>Semeia a Regra 1 (múltiplas falhas de login) com os parâmetros do seed real.</summary>
    public static DetectionRule SeedRule1(AppDbContext db, Guid? playbookId = null)
    {
        var rule = new DetectionRule
        {
            Id = Guid.NewGuid(),
            Name = "Múltiplas falhas de login",
            Description = "Mais de 5 falhas de login do mesmo usuário em 10 minutos.",
            EventType = EventType.LoginFailed,
            Severity = Severity.High,
            Threshold = 5,
            TimeWindowMinutes = 10,
            Enabled = true,
            RecommendedPlaybookId = playbookId,
            CreatedAt = DateTime.UtcNow
        };
        db.DetectionRules.Add(rule);
        db.SaveChanges();
        return rule;
    }

    /// <summary>Cria um alerta vinculado à Regra 1 informada.</summary>
    public static Alert AddAlert(
        AppDbContext db,
        DetectionRule rule,
        string username,
        Severity severity = Severity.High,
        AlertStatus status = AlertStatus.Open,
        DateTime? createdAt = null)
    {
        var alert = new Alert
        {
            Id = Guid.NewGuid(),
            RuleId = rule.Id,
            RuleName = rule.Name,
            Title = $"Múltiplas falhas de login para o usuário {username}",
            Description = "Alerta de teste.",
            Severity = severity,
            Status = status,
            DedupKey = $"rule:{rule.Id}:username:{username.ToLower()}",
            Username = username,
            SourceIp = "10.0.0.1",
            RecommendedPlaybookId = rule.RecommendedPlaybookId,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
        db.Alerts.Add(alert);
        db.SaveChanges();
        return alert;
    }

    public static SecurityEvent AddLoginFailed(AppDbContext db, string? username, DateTime occurredAt)
    {
        var ev = new SecurityEvent
        {
            Id = Guid.NewGuid(),
            EventType = EventType.LoginFailed,
            Username = username,
            SourceIp = "10.0.0.1",
            Severity = Severity.Medium,
            Message = "Falha de login",
            OccurredAt = occurredAt,
            CreatedAt = DateTime.UtcNow
        };
        db.SecurityEvents.Add(ev);
        db.SaveChanges();
        return ev;
    }
}

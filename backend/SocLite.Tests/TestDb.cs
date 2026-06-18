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
        => AddEvent(db, EventType.LoginFailed, occurredAt, username: username, sourceIp: "10.0.0.1");

    /// <summary>
    /// Semeia uma regra genérica com os parâmetros informados (espelha o seed real).
    /// Usado pelos testes das Regras 2–7.
    /// </summary>
    public static DetectionRule SeedRule(
        AppDbContext db,
        EventType eventType,
        Severity severity,
        string? name = null,
        int? threshold = null,
        int? windowMinutes = null,
        bool enabled = true,
        Guid? playbookId = null)
    {
        var rule = new DetectionRule
        {
            Id = Guid.NewGuid(),
            Name = name ?? $"Regra {eventType}",
            Description = $"Regra de teste para {eventType}.",
            EventType = eventType,
            Severity = severity,
            Threshold = threshold,
            TimeWindowMinutes = windowMinutes,
            Enabled = enabled,
            RecommendedPlaybookId = playbookId,
            CreatedAt = DateTime.UtcNow
        };
        db.DetectionRules.Add(rule);
        db.SaveChanges();
        return rule;
    }

    /// <summary>Semeia um ativo com a criticidade informada (usado pela Regra 4).</summary>
    public static Asset AddAsset(AppDbContext db, Criticality criticality, string name = "SRV-TESTE-01")
    {
        var asset = new Asset
        {
            Id = Guid.NewGuid(),
            Name = name,
            Type = AssetType.Server,
            Criticality = criticality,
            CreatedAt = DateTime.UtcNow
        };
        db.Assets.Add(asset);
        db.SaveChanges();
        return asset;
    }

    /// <summary>Cria e persiste um evento genérico.</summary>
    public static SecurityEvent AddEvent(
        AppDbContext db,
        EventType eventType,
        DateTime occurredAt,
        string? username = null,
        string? sourceIp = null,
        Guid? assetId = null,
        string? rawData = null,
        Severity severity = Severity.Medium)
    {
        var ev = new SecurityEvent
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            Username = username,
            SourceIp = sourceIp,
            AssetId = assetId,
            RawData = rawData,
            Severity = severity,
            Message = $"Evento {eventType}",
            OccurredAt = occurredAt,
            CreatedAt = DateTime.UtcNow
        };
        db.SecurityEvents.Add(ev);
        db.SaveChanges();
        return ev;
    }

    /// <summary>Cria um alerta arbitrário (para testar supressão por dedupKey/status).</summary>
    public static Alert AddAlertWithDedup(
        AppDbContext db,
        DetectionRule rule,
        string dedupKey,
        AlertStatus status)
    {
        var alert = new Alert
        {
            Id = Guid.NewGuid(),
            RuleId = rule.Id,
            RuleName = rule.Name,
            Title = "Alerta de teste",
            Description = "Alerta de teste.",
            Severity = rule.Severity,
            Status = status,
            DedupKey = dedupKey,
            RecommendedPlaybookId = rule.RecommendedPlaybookId,
            CreatedAt = DateTime.UtcNow
        };
        db.Alerts.Add(alert);
        db.SaveChanges();
        return alert;
    }
}

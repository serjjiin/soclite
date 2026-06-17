using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SocLite.Api.Domain;

namespace SocLite.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();
    public DbSet<DetectionRule> DetectionRules => Set<DetectionRule>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Playbook> Playbooks => Set<Playbook>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Enums persistidos como string (ADR-005).
        modelBuilder.Entity<Asset>(e =>
        {
            e.Property(a => a.Name).IsRequired().HasMaxLength(200);
            e.Property(a => a.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(a => a.Criticality).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.IpAddress).HasMaxLength(45);
            e.Property(a => a.Hostname).HasMaxLength(255);
            e.Property(a => a.Owner).HasMaxLength(200);
        });

        modelBuilder.Entity<SecurityEvent>(e =>
        {
            e.Property(s => s.EventType).HasConversion<string>().HasMaxLength(40);
            e.Property(s => s.Severity).HasConversion<string>().HasMaxLength(20);
            e.Property(s => s.Username).HasMaxLength(200);
            e.Property(s => s.SourceIp).HasMaxLength(45);
            e.Property(s => s.Message).IsRequired();
            e.Property(s => s.RawData).HasColumnType("jsonb");

            e.HasOne(s => s.Asset)
                .WithMany()
                .HasForeignKey(s => s.AssetId)
                .OnDelete(DeleteBehavior.SetNull);

            // Índices para as consultas de janela (ADR-003) e filtros.
            e.HasIndex(s => s.EventType);
            e.HasIndex(s => new { s.Username, s.EventType, s.OccurredAt });
            e.HasIndex(s => new { s.SourceIp, s.EventType, s.OccurredAt });
            e.HasIndex(s => s.OccurredAt);
        });

        modelBuilder.Entity<DetectionRule>(e =>
        {
            e.Property(r => r.Name).IsRequired().HasMaxLength(200);
            e.Property(r => r.Description).IsRequired();
            e.Property(r => r.EventType).HasConversion<string>().HasMaxLength(40);
            e.Property(r => r.Severity).HasConversion<string>().HasMaxLength(20);

            e.HasOne(r => r.RecommendedPlaybook)
                .WithMany()
                .HasForeignKey(r => r.RecommendedPlaybookId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(r => new { r.EventType, r.Enabled });
        });

        modelBuilder.Entity<Alert>(e =>
        {
            e.Property(a => a.RuleName).IsRequired().HasMaxLength(200);
            e.Property(a => a.Title).IsRequired().HasMaxLength(300);
            e.Property(a => a.Description).IsRequired();
            e.Property(a => a.Severity).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.DedupKey).IsRequired().HasMaxLength(300);
            e.Property(a => a.Username).HasMaxLength(200);
            e.Property(a => a.SourceIp).HasMaxLength(45);

            // Vínculo de verdade com a regra; não apaga em cascata.
            e.HasOne(a => a.Rule)
                .WithMany()
                .HasForeignKey(a => a.RuleId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Asset)
                .WithMany()
                .HasForeignKey(a => a.AssetId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(a => a.RecommendedPlaybook)
                .WithMany()
                .HasForeignKey(a => a.RecommendedPlaybookId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(a => a.Status);
            e.HasIndex(a => a.Severity);
            e.HasIndex(a => a.CreatedAt);
            e.HasIndex(a => a.DedupKey);
        });

        // Steps como jsonb (lista de strings serializada em JSON).
        var stepsConverter = new ValueConverter<List<string>, string>(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null)
                 ?? new List<string>());

        var stepsComparer = new ValueComparer<List<string>>(
            (a, b) => (a ?? new List<string>()).SequenceEqual(b ?? new List<string>()),
            v => v.Aggregate(0, (acc, s) => HashCode.Combine(acc, s.GetHashCode())),
            v => v.ToList());

        modelBuilder.Entity<Playbook>(e =>
        {
            e.Property(p => p.Key).IsRequired().HasMaxLength(100);
            e.Property(p => p.Title).IsRequired().HasMaxLength(200);
            e.Property(p => p.Description).IsRequired();

            e.Property(p => p.Steps)
                .HasColumnType("jsonb")
                .HasConversion(stepsConverter, stepsComparer);

            e.HasIndex(p => p.Key).IsUnique();
        });
    }
}

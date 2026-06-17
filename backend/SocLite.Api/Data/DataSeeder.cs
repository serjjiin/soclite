using Microsoft.EntityFrameworkCore;
using SocLite.Api.Domain;

namespace SocLite.Api.Data;

/// <summary>
/// Carga inicial de dados (Tarefa 3). Popula ativos de exemplo, playbooks e regras
/// de detecção para que a demo nunca comece vazia.
///
/// Idempotente: cada item é inserido apenas se ainda não existir, identificado por
/// uma chave estável (Playbook.Key, Asset.Name, DetectionRule.Name). Rodar o seed
/// várias vezes não duplica dados.
///
/// Conforme ADR-002, a DetectionRule guarda apenas metadados/parâmetros; a lógica
/// de avaliação das regras NÃO é implementada aqui (ver Tarefa 7).
/// </summary>
public static class DataSeeder
{
    public static void Seed(AppDbContext db)
    {
        var now = DateTime.UtcNow;

        SeedAssets(db, now);
        SeedPlaybooks(db, now);
        db.SaveChanges();

        // As regras dependem dos playbooks já persistidos para vincular o
        // RecommendedPlaybookId pela Key estável.
        SeedDetectionRules(db, now);
        db.SaveChanges();
    }

    private static void SeedAssets(AppDbContext db, DateTime now)
    {
        // Ativos fictícios de uma pequena clínica. Nenhum dado pessoal real.
        var assets = new[]
        {
            new Asset { Name = "SRV-APP-01", Type = AssetType.Server, IpAddress = "10.0.10.11", Hostname = "srv-app-01", Criticality = Criticality.High, Owner = "Equipe de TI" },
            new Asset { Name = "SRV-DB-01", Type = AssetType.Database, IpAddress = "10.0.10.12", Hostname = "srv-db-01", Criticality = Criticality.Critical, Owner = "Equipe de TI" },
            new Asset { Name = "PC-RECEPCAO-01", Type = AssetType.Workstation, IpAddress = "10.0.20.31", Hostname = "pc-recepcao-01", Criticality = Criticality.Medium, Owner = "Recepção" },
            new Asset { Name = "FW-EDGE-01", Type = AssetType.Firewall, IpAddress = "10.0.0.1", Hostname = "fw-edge-01", Criticality = Criticality.High, Owner = "Equipe de TI" },
            new Asset { Name = "API-AGENDAMENTO", Type = AssetType.Application, IpAddress = "10.0.10.20", Hostname = "api-agendamento", Criticality = Criticality.High, Owner = "Equipe de Desenvolvimento" },
        };

        var existingNames = db.Assets.Select(a => a.Name).ToHashSet();
        foreach (var asset in assets.Where(a => !existingNames.Contains(a.Name)))
        {
            asset.CreatedAt = now;
            db.Assets.Add(asset);
        }
    }

    private static void SeedPlaybooks(AppDbContext db, DateTime now)
    {
        var playbooks = new[]
        {
            new Playbook
            {
                Key = "multiple-failed-logins",
                Title = "Multiple failed logins",
                Description = "Investigar possível tentativa de força bruta ou uso indevido de credenciais.",
                Steps = new List<string>
                {
                    "Verificar usuário afetado.",
                    "Verificar IP de origem.",
                    "Confirmar se houve login bem-sucedido após as falhas.",
                    "Validar com o usuário se as tentativas foram legítimas.",
                    "Bloquear temporariamente a conta, se necessário.",
                    "Solicitar troca de senha.",
                    "Verificar outros eventos do mesmo IP.",
                    "Registrar evidências.",
                    "Encerrar como resolvido ou falso positivo.",
                },
            },
            new Playbook
            {
                Key = "admin-login-after-hours",
                Title = "Admin login after hours",
                Description = "Investigar uso administrativo fora do padrão.",
                Steps = new List<string>
                {
                    "Identificar conta administrativa utilizada.",
                    "Verificar horário e origem do acesso.",
                    "Confirmar com o responsável se o acesso era esperado.",
                    "Revisar ações realizadas após o login.",
                    "Trocar senha ou revogar sessão, se necessário.",
                    "Registrar evidências.",
                    "Encerrar ou escalar o incidente.",
                },
            },
            new Playbook
            {
                Key = "privileged-user-created",
                Title = "Privileged user created",
                Description = "Investigar criação de usuário privilegiado.",
                Steps = new List<string>
                {
                    "Identificar quem criou a conta.",
                    "Verificar justificativa da criação.",
                    "Conferir permissões atribuídas.",
                    "Remover ou desabilitar a conta se não for autorizada.",
                    "Revisar outros eventos próximos.",
                    "Registrar evidências.",
                    "Escalar para gestão se necessário.",
                },
            },
            new Playbook
            {
                Key = "malware-detected",
                Title = "Malware detected",
                Description = "Conter possível infecção por malware.",
                Steps = new List<string>
                {
                    "Identificar ativo afetado.",
                    "Isolar o equipamento da rede, se necessário.",
                    "Verificar eventos recentes.",
                    "Preservar evidências.",
                    "Executar verificação de segurança.",
                    "Confirmar status de backups.",
                    "Remover ameaça.",
                    "Monitorar recorrência.",
                },
            },
            new Playbook
            {
                Key = "large-data-transfer",
                Title = "Large data transfer",
                Description = "Investigar possível exfiltração de dados.",
                Steps = new List<string>
                {
                    "Identificar origem e destino da transferência.",
                    "Verificar usuário ou processo associado.",
                    "Confirmar se a transferência era autorizada.",
                    "Identificar tipo de dado envolvido.",
                    "Avaliar impacto em dados pessoais ou sensíveis.",
                    "Preservar logs.",
                    "Acionar responsável por proteção de dados, se necessário.",
                    "Registrar conclusão.",
                },
            },
            new Playbook
            {
                Key = "critical-service-stopped",
                Title = "Critical service stopped",
                Description = "Investigar parada de serviço crítico em ativo importante.",
                Steps = new List<string>
                {
                    "Identificar o serviço e o ativo afetado.",
                    "Verificar se a parada foi planejada (manutenção ou janela de mudança).",
                    "Conferir eventos recentes no mesmo ativo.",
                    "Confirmar com o responsável pelo ativo.",
                    "Restabelecer o serviço conforme procedimento, se aplicável.",
                    "Registrar evidências.",
                    "Encerrar ou escalar o incidente.",
                },
            },
        };

        var existingKeys = db.Playbooks.Select(p => p.Key).ToHashSet();
        foreach (var playbook in playbooks.Where(p => !existingKeys.Contains(p.Key)))
        {
            playbook.CreatedAt = now;
            db.Playbooks.Add(playbook);
        }
    }

    private static void SeedDetectionRules(AppDbContext db, DateTime now)
    {
        // Vínculo regra -> playbook pela Key estável (ADR-002). A Regra 5 (acesso
        // negado repetido) não possui playbook dedicado em docs/PLAYBOOKS.md.
        var playbookIdByKey = db.Playbooks.ToDictionary(p => p.Key, p => p.Id);

        Guid? PlaybookId(string? key) =>
            key is not null && playbookIdByKey.TryGetValue(key, out var id) ? id : null;

        var rules = new[]
        {
            new DetectionRule
            {
                Name = "Múltiplas falhas de login",
                Description = "Mais de 5 falhas de login do mesmo usuário em 10 minutos.",
                EventType = EventType.LoginFailed,
                Severity = Severity.High,
                Threshold = 5,
                TimeWindowMinutes = 10,
                Enabled = true,
                RecommendedPlaybookId = PlaybookId("multiple-failed-logins"),
            },
            new DetectionRule
            {
                Name = "Login administrativo fora do horário comercial",
                Description = "Login administrativo (AdminLogin) fora da janela comercial (08:00–18:00).",
                EventType = EventType.AdminLogin,
                Severity = Severity.High,
                Enabled = true,
                RecommendedPlaybookId = PlaybookId("admin-login-after-hours"),
            },
            new DetectionRule
            {
                Name = "Criação de usuário privilegiado",
                Description = "Criação de novo usuário privilegiado (AdminUserCreated).",
                EventType = EventType.AdminUserCreated,
                Severity = Severity.Critical,
                Enabled = true,
                RecommendedPlaybookId = PlaybookId("privileged-user-created"),
            },
            new DetectionRule
            {
                Name = "Serviço crítico parado",
                Description = "Parada de serviço (ServiceStopped) em ativo de criticidade High ou Critical.",
                EventType = EventType.ServiceStopped,
                Severity = Severity.High,
                Enabled = true,
                RecommendedPlaybookId = PlaybookId("critical-service-stopped"),
            },
            new DetectionRule
            {
                Name = "Acesso negado repetido",
                Description = "Mais de 10 acessos negados (AccessDenied) do mesmo usuário ou IP em 15 minutos.",
                EventType = EventType.AccessDenied,
                Severity = Severity.Medium,
                Threshold = 10,
                TimeWindowMinutes = 15,
                Enabled = true,
                RecommendedPlaybookId = null,
            },
            new DetectionRule
            {
                Name = "Malware detectado",
                Description = "Detecção de malware (MalwareDetected) em endpoint ou servidor.",
                EventType = EventType.MalwareDetected,
                Severity = Severity.Critical,
                Enabled = true,
                RecommendedPlaybookId = PlaybookId("malware-detected"),
            },
            new DetectionRule
            {
                Name = "Transferência incomum de dados",
                Description = "Transferência incomum de grande volume de dados (LargeDataTransfer).",
                EventType = EventType.LargeDataTransfer,
                Severity = Severity.High,
                Enabled = true,
                RecommendedPlaybookId = PlaybookId("large-data-transfer"),
            },
        };

        var existingNames = db.DetectionRules.Select(r => r.Name).ToHashSet();
        foreach (var rule in rules.Where(r => !existingNames.Contains(r.Name)))
        {
            rule.CreatedAt = now;
            db.DetectionRules.Add(rule);
        }
    }
}

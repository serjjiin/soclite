# Instruções para agentes de codificação — SOC Lite

Você está trabalhando no projeto SOC Lite.

## Identidade do projeto

SOC Lite é uma ferramenta web própria para monitoramento básico de eventos de segurança e apoio à resposta a incidentes em pequenas e médias empresas.

O projeto NÃO deve ser tratado como um agregador de ferramentas prontas. Não integre Wazuh, TheHive, Grafana, Splunk, Elastic, OpenSearch ou ferramentas similares no MVP, a menos que seja explicitamente solicitado.

A proposta é criar uma aplicação funcional própria, com backend, banco, frontend e regras simples de detecção.

## Objetivo do MVP

Criar um mini-SIEM simplificado com:

- Cadastro de ativos.
- Recebimento de eventos por API.
- Armazenamento dos eventos.
- Motor simples de regras.
- Geração automática de alertas.
- Dashboard básico.
- Gestão de alertas/incidentes.
- Playbooks de resposta.

## Stack padrão

- Backend: ASP.NET Core 8 Web API.
- Banco de dados: PostgreSQL.
- ORM: Entity Framework Core.
- Frontend: Vue 3 com TypeScript.
- Containerização: Docker Compose.

Se alguma decisão técnica não estiver documentada, proponha antes de implementar.

## Regras de desenvolvimento

- Mantenha o projeto simples e incremental.
- Não implemente funcionalidades fora do escopo do MVP sem autorização.
- Prefira código claro a abstrações complexas.
- Crie commits ou etapas pequenas e revisáveis.
- Antes de alterar muitos arquivos, explique o plano.
- Após implementar, informe arquivos alterados, como testar e próximos passos.
- Não armazene senhas ou segredos no repositório.
- Use variáveis de ambiente para configurações sensíveis.
- Não implemente ações automáticas destrutivas, como bloquear usuários, matar processos ou apagar arquivos.

## Fluxo funcional esperado

1. A API recebe um evento em `POST /api/events`.
2. O backend valida e salva o evento.
3. O motor de regras avalia o evento e o histórico recente.
4. Se uma regra for acionada, um alerta é criado.
5. O frontend mostra alertas abertos no dashboard.
6. O usuário pode alterar status do alerta.
7. O alerta pode exibir um playbook recomendado.

## Entidades principais

- Asset
- SecurityEvent
- DetectionRule
- Alert
- Playbook
- User

## Status de alerta

- Open
- InAnalysis
- Contained
- Resolved
- FalsePositive

## Severidades

- Low
- Medium
- High
- Critical

## Fora do escopo inicial

Não implementar no MVP:

- Agente Windows.
- Coleta real de syslog.
- Machine learning.
- Integração com SIEM externo.
- Integração com EDR.
- Bloqueio automático de conta.
- Multi-tenant.
- Sistema avançado de permissões.
- Threat intelligence externa.
- Relatórios em PDF.
- Integração com e-mail, Telegram ou Slack.

Esses itens podem entrar no roadmap, mas não no MVP inicial.

## Definição de pronto

Uma funcionalidade só deve ser considerada pronta quando:

- compilar sem erros;
- tiver endpoint ou tela funcional;
- possuir validação básica;
- estiver documentada no README ou em docs quando necessário;
- tiver instrução clara de teste manual.

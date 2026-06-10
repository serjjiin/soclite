# Arquitetura — SOC Lite

## Visão geral

O SOC Lite será composto por backend, banco de dados e frontend.

## Componentes

- Backend ASP.NET Core 8 Web API
- PostgreSQL
- Entity Framework Core
- Frontend Vue 3 TypeScript
- Docker Compose para execução local

## Fluxo

Fontes de eventos ou simulador → API `/api/events` → Banco de dados → Motor de regras → Alertas → Dashboard → Playbooks e atualização de status

## Decisões iniciais

- O MVP não usa SIEM externo.
- O motor de regras é **híbrido**: a lógica de avaliação fica no código (classes/
  serviços de regra) e os metadados e parâmetros simples ficam no banco, como
  `enabled`, `severity`, `threshold`, `timeWindowMinutes` e `recommendedPlaybookId`.
  Ver [ADR-002](adr/ADR-002-motor-de-regras-hibrido.md) e
  [ADR-005](adr/ADR-005-modelagem-eventos-alertas.md).
- O frontend consome a API diretamente.
- O projeto deve ser funcional localmente com Docker Compose.

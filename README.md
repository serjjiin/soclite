# SOC Lite

SOC Lite é uma ferramenta web funcional para monitoramento básico de eventos de segurança e apoio à resposta a incidentes em pequenas e médias empresas.

O objetivo do projeto é criar um mini-SIEM simplificado, próprio, sem depender de ferramentas como Wazuh, TheHive, Grafana ou Splunk. A ferramenta deve receber eventos por API, aplicar regras de detecção simples, gerar alertas, exibir um dashboard e orientar a resposta por playbooks.

## Objetivos do MVP

- Cadastrar ativos monitorados.
- Receber eventos de segurança por API.
- Armazenar eventos em banco de dados.
- Aplicar regras simples de detecção.
- Gerar alertas com severidade e status.
- Exibir dashboard básico.
- Exibir playbooks de resposta por tipo de alerta.
- Permitir atualização do status do alerta.

## Stack sugerida

- Backend: ASP.NET Core 8 Web API
- Banco: PostgreSQL
- Frontend: Vue 3 + TypeScript
- Deploy local: Docker Compose

## Fluxo principal

1. Um evento de segurança chega via API.
2. O evento é salvo no banco.
3. O motor de regras avalia se há condição suspeita.
4. Se uma regra for acionada, um alerta é criado.
5. O alerta aparece no dashboard.
6. O usuário analisa o alerta e segue o playbook recomendado.
7. O status do alerta é atualizado até o encerramento.

## Escopo inicial

Este projeto é um MVP acadêmico/portfólio. Ele deve ser simples, funcional e demonstrável.

## Como rodar localmente

Pré-requisitos: Docker e Docker Compose.

1. Copie as variáveis de ambiente de exemplo e ajuste se necessário:

   ```bash
   cp .env.example .env
   ```

2. Suba o ambiente (PostgreSQL + backend + frontend):

   ```bash
   docker compose up --build
   ```

   O backend só inicia após o PostgreSQL ficar saudável (healthcheck).

Serviços expostos:

- Backend (API): http://localhost:8080
- Frontend (Vue): http://localhost:5173
- PostgreSQL: localhost:5432

Para parar:

```bash
docker compose down
```

## Como testar o healthcheck

- Via navegador/cURL na API:

  ```bash
  curl http://localhost:8080/api/health
  ```

  Resposta esperada (exemplo):

  ```json
  {
    "status": "ok",
    "service": "SocLite.Api",
    "timeUtc": "2026-06-10T12:00:00Z",
    "businessTimezone": "America/Sao_Paulo",
    "databaseConfigured": true,
    "ingestionApiKeyConfigured": true
  }
  ```

- Via frontend: abra http://localhost:5173. A página inicial chama `GET /api/health`
  e mostra se a API está **online**, além dos indicadores de configuração.

> Estado atual (Tarefa 1 — scaffold): apenas estrutura inicial e healthcheck.
> Ainda não há entidades, regras, CRUD nem migrations. O plano completo está em
> `docs/IMPLEMENTATION_PLAN.md`.

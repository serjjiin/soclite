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

## Como validar as tabelas no PostgreSQL

As migrations são aplicadas automaticamente na inicialização do backend
(`db.Database.Migrate()`), após o Postgres ficar saudável. Para conferir que o
schema foi criado:

```bash
# Lista as tabelas do banco (use as credenciais do seu .env).
docker exec -it soclite-postgres psql -U soclite -d soclite -c "\dt"
```

Tabelas esperadas: `Assets`, `SecurityEvents`, `DetectionRules`, `Alerts`,
`Playbooks` e o controle de migrations `__EFMigrationsHistory`.

```bash
# Confirma que a migration InitialCreate foi registrada.
docker exec -it soclite-postgres psql -U soclite -d soclite \
  -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory";'
```

## Como validar o seed inicial

Na inicialização, o backend aplica as migrations e roda um **seed idempotente**
(ativos de exemplo, 6 playbooks e 7 regras de detecção). Rodar o backend várias
vezes **não** duplica os dados.

```bash
# Contagens esperadas: 5 ativos, 6 playbooks, 7 regras.
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT (SELECT COUNT(*) FROM "Assets")          AS assets,
         (SELECT COUNT(*) FROM "Playbooks")       AS playbooks,
         (SELECT COUNT(*) FROM "DetectionRules")  AS rules;'

# Lista os ativos.
docker exec -it soclite-postgres psql -U soclite -d soclite \
  -c 'SELECT "Name", "Type", "Criticality" FROM "Assets" ORDER BY "Name";'

# Lista os playbooks.
docker exec -it soclite-postgres psql -U soclite -d soclite \
  -c 'SELECT "Key", "Title" FROM "Playbooks" ORDER BY "Key";'

# Lista as regras e o playbook recomendado vinculado (NULL = sem playbook).
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT r."Name", r."EventType", r."Severity", r."Threshold",
         r."TimeWindowMinutes", p."Key" AS playbook
  FROM "DetectionRules" r
  LEFT JOIN "Playbooks" p ON p."Id" = r."RecommendedPlaybookId"
  ORDER BY r."Name";'
```

Para confirmar a idempotência, reinicie o backend e rode novamente a contagem —
os números devem permanecer 5 / 6 / 7:

```bash
docker compose restart backend
```

## Estado atual

- **Tarefa 1 — concluída**: scaffold do backend (ASP.NET Core 8), frontend
  (Vue 3 + TypeScript), `docker-compose.yml` e healthcheck (`GET /api/health`).
- **Tarefa 2 — concluída**: entidades de domínio (`Asset`, `SecurityEvent`,
  `DetectionRule`, `Alert`, `Playbook` + enums), `AppDbContext`, EF Core sobre
  PostgreSQL e a migration inicial `InitialCreate`.
- **Tarefa 3 — concluída**: seed inicial idempotente (5 ativos de exemplo,
  6 playbooks e 7 regras de detecção) executado no startup, após as migrations.
  As regras guardam apenas metadados/parâmetros (ADR-002); a lógica de avaliação
  ainda não existe.

Ainda **não** há CRUD de ativos, ingestão de eventos, motor de regras, dashboard
de negócio nem simulador. O plano completo está em `docs/IMPLEMENTATION_PLAN.md`.

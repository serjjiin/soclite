# Status Atual — SOC Lite (checkpoint)

> **Data do checkpoint:** 2026-06-17
>
> Documento de ponto de parada para retomada do projeto. Resume o que está pronto,
> o que falta e como subir/testar o ambiente rapidamente.

## Git

- **Branch atual:** `main`
- **Estado:** árvore limpa, sincronizada com `origin/main` (0 à frente / 0 atrás).
- **Último commit/merge relevante:** `a71bc7d` — *Merge pull request #2 from
  serjjiin/feat/task-4-assets-crud* (traz o commit `550a064 feat: add assets CRUD API`).
- **Repositório:** https://github.com/serjjiin/soclite (privado).

### PRs mergeados

| PR | Título | Tarefa |
|----|--------|--------|
| [#1](https://github.com/serjjiin/soclite/pull/1) | feat: add initial seed data | Tarefa 3 |
| [#2](https://github.com/serjjiin/soclite/pull/2) | feat: add assets CRUD API | Tarefa 4 |

### Histórico recente

```
a71bc7d Merge pull request #2 from serjjiin/feat/task-4-assets-crud
550a064 feat: add assets CRUD API
a8de950 Merge pull request #1 from serjjiin/feat/task-3-seed
051fb49 feat: add initial seed data
c0e0a86 feat: add domain model and EF Core initial migration
8904e4c chore: scaffold inicial do SOC Lite (Tarefa 1)
```

## Tarefas concluídas

- **Tarefa 1 — Scaffold**: backend ASP.NET Core 8, frontend Vue 3 + TypeScript,
  `docker-compose.yml` (postgres + backend + frontend) com healthcheck e
  `GET /api/health`.
- **Tarefa 2 — Domínio + EF Core**: entidades (`Asset`, `SecurityEvent`,
  `DetectionRule`, `Alert`, `Playbook` + enums), `AppDbContext`, EF Core sobre
  PostgreSQL e migration inicial `InitialCreate`.
- **Tarefa 3 — Seed inicial**: seed idempotente no startup com 5 ativos,
  6 playbooks e 7 regras de detecção (regras guardam apenas metadados — ADR-002).
- **Tarefa 4 — CRUD de Assets**: `GET/POST/PUT/DELETE /api/assets` com validação
  (FluentValidation), enums fechados, unicidade de nome (409) e erros 400/404.

## O que já funciona

- Subir todo o ambiente com `docker compose up --build`.
- Healthcheck da API (`GET /api/health`).
- Banco modelado e migrado automaticamente no startup.
- Seed garante dados iniciais (idempotente — rodar várias vezes não duplica).
- CRUD completo de ativos via API, com validação e tratamento de erros.

## O que ainda não existe

- Ingestão de eventos (`POST /api/events`) e listagem de eventos.
- Motor de regras / detecção e geração de alertas.
- API de alertas e playbooks; `GET /api/dashboard/summary`.
- Frontend de negócio (telas de Assets, dashboard, alertas) — só há a home com
  healthcheck.
- Script simulador em `scripts/`.

## Como rodar o projeto

Pré-requisitos: Docker e Docker Compose.

```bash
# .env já deve existir localmente; se não:
cp .env.example .env

docker compose up --build
# Backend:   http://localhost:8080
# Frontend:  http://localhost:5173
# Postgres:  localhost:5432

docker compose down   # parar
```

## Testes rápidos

### Healthcheck

```bash
curl http://localhost:8080/api/health
# esperado: status ok + databaseConfigured:true + ingestionApiKeyConfigured:true
```

### Seed (contagens esperadas: 5 ativos / 6 playbooks / 7 regras)

```bash
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT (SELECT COUNT(*) FROM "Assets")         AS assets,
         (SELECT COUNT(*) FROM "Playbooks")      AS playbooks,
         (SELECT COUNT(*) FROM "DetectionRules") AS rules;'
```

### CRUD de Assets

```bash
# Listar (inclui os 5 ativos do seed)
curl http://localhost:8080/api/assets

# Criar (201 + id)
curl -X POST http://localhost:8080/api/assets \
  -H "Content-Type: application/json" \
  -d '{"name":"PC-TESTE-01","type":"Workstation","ipAddress":"192.168.10.50","hostname":"pc-teste-01","criticality":"Medium","owner":"Equipe de TI"}'

# Buscar / Atualizar / Remover (use o id retornado acima)
curl http://localhost:8080/api/assets/<id>
curl -X PUT http://localhost:8080/api/assets/<id> \
  -H "Content-Type: application/json" \
  -d '{"name":"PC-TESTE-01","type":"Workstation","ipAddress":"192.168.10.51","hostname":"pc-teste-01","criticality":"High","owner":"Equipe de Segurança"}'
curl -X DELETE http://localhost:8080/api/assets/<id>
```

Erros esperados: `400` (payload inválido), `404` (id inexistente), `409` (nome duplicado).

## Próxima tarefa recomendada

**Tarefa 5 — Tela de Assets no frontend** (Vue 3 + TypeScript): listar, cadastrar,
editar e remover ativos consumindo a API `/api/assets` já validada.

- **Branch sugerida para retomada:** `feat/task-5-assets-ui` (criar a partir da
  `main` atualizada).

O plano completo está em [`docs/IMPLEMENTATION_PLAN.md`](IMPLEMENTATION_PLAN.md).

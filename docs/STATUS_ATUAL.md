# Status Atual — SOC Lite (checkpoint)

> **Data do checkpoint:** 2026-12-08
>
> Documento de ponto de parada para retomada do projeto. Resume o que está pronto,
> o que falta e como subir/testar o ambiente rapidamente.

## 🏁 MVP 0.1 — ENCERRADO

O **MVP 0.1 do SOC Lite está concluído** (Marcos 1–5). Todo o fluxo funcional do
mini-SIEM está implementado, testado e demonstrável de ponta a ponta:

> **ativo → evento (API) → motor de regras → alerta priorizado → deduplicação →
> dashboard → gestão de status → playbook recomendado.**

- As 7 regras de detecção do MVP estão implementadas (Regras 1–7).
- Simulador de demonstração reproduz e valida os 7 cenários (7/7 PASS).
- Roteiro/checklist de apresentação em `docs/DEMO_ROTEIRO.md`.
- Testes unitários do backend passando (44/44 no encerramento do MVP; 59/59 após a
  Tarefa 12A — xUnit + EF Core InMemory).

Próximas evoluções são itens de **roadmap (pós-MVP)** — ver a seção *Roadmap (pós-MVP
0.1)* ao final e `docs/ROADMAP.md`.

## Git

- **Último merge na `main`:** `321880a` — *Merge pull request #13 from
  serjjiin/feat/task-11-user-manual* (traz `7b86a25 docs: add SOC Lite user manual`).
- **Repositório:** https://github.com/serjjiin/soclite (público — não versionar dados
  pessoais nem segredos).

### PRs mergeados

| PR | Título | Tarefa |
|----|--------|--------|
| [#1](https://github.com/serjjiin/soclite/pull/1) | feat: add initial seed data | Tarefa 3 |
| [#2](https://github.com/serjjiin/soclite/pull/2) | feat: add assets CRUD API | Tarefa 4 |
| [#3](https://github.com/serjjiin/soclite/pull/3) | feat: add assets frontend UI | Tarefa 5 |
| [#4](https://github.com/serjjiin/soclite/pull/4) | feat: add events ingestion API | Tarefa 6 |
| [#5](https://github.com/serjjiin/soclite/pull/5) | feat: add initial rule engine | Tarefa 7 |
| [#6](https://github.com/serjjiin/soclite/pull/6) | feat: add alerts and dashboard APIs | Tarefa 8 |
| [#7](https://github.com/serjjiin/soclite/pull/7) | feat: add alerts dashboard UI | Tarefa 9 |
| [#8](https://github.com/serjjiin/soclite/pull/8) | style: polish security dashboard UI | Tarefa 9.1 |
| [#9](https://github.com/serjjiin/soclite/pull/9) | feat: add remaining detection rules | Tarefa 10A |
| [#10](https://github.com/serjjiin/soclite/pull/10) | feat: add demo event simulator | Tarefa 10B |
| [#11](https://github.com/serjjiin/soclite/pull/11) | docs: add final demo guide | Tarefa 10C |
| [#12](https://github.com/serjjiin/soclite/pull/12) | docs: close MVP 0.1 and update status | Encerramento MVP 0.1 |
| [#13](https://github.com/serjjiin/soclite/pull/13) | docs: add SOC Lite user manual | Tarefa 11 |

### PRs em revisão

| PR | Título | Tarefa |
|----|--------|--------|
| [#14](https://github.com/serjjiin/soclite/pull/14) | docs: add Module 3 pitch slides and script | Pitch (Módulo 3) |
| [#15](https://github.com/serjjiin/soclite/pull/15) | feat: add detection rules management API | Tarefa 12A |
| *(PR da 12B, empilhado sobre o #15)* | feat: add detection rules management UI | Tarefa 12B |

### Histórico recente

```
321880a Merge pull request #13 from serjjiin/feat/task-11-user-manual
7b86a25 docs: add SOC Lite user manual
aa901bd Merge pull request #12 from serjjiin/chore/close-mvp-0-1
5b5e5dc docs: close MVP 0.1 and update status
754e8ae Merge pull request #11 from serjjiin/feat/task-10c-demo-script
12cf4f4 docs: add final demo guide
5883a83 Merge pull request #10 from serjjiin/feat/task-10b-simulator
e558f0f feat: add demo event simulator
11c8b18 Merge pull request #9 from serjjiin/feat/task-10a-detection-rules
fc13ef0 feat: add remaining detection rules
770fe1a Merge pull request #8 from serjjiin/feat/task-9-1-security-ui-polish
d8afcc4 Merge pull request #7 from serjjiin/feat/task-9-alerts-dashboard-ui
2dd422c Merge pull request #6 from serjjiin/feat/task-8-alerts-api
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
- **Tarefa 5 — Tela de Assets (frontend)**: rota `/assets` (Vue 3) com listar,
  criar, editar e remover, validação básica no cliente e tratamento de 400/409.
- **Tarefa 6 — Ingestão de eventos**: `POST/GET /api/events` e `GET /api/events/{id}`,
  `POST` protegido por `X-Api-Key` (ADR-004), validação, `rawData` em `jsonb`,
  ordenação por mais recentes com limite (50/200).
- **Tarefa 7 — Motor de regras inicial**: `Detection/` (`IDetectionRule`,
  `RuleEngine`, `MultipleFailedLoginsRule`) avaliado no `POST /api/events`
  (ADR-002/003). Regra 1 cria alerta `High` na 6ª falha de login do mesmo usuário
  em 10 min, com supressão por `dedupKey` (ADR-007). Testes xUnit + EF Core InMemory.
- **Tarefa 8 — API de alertas, playbooks e dashboard**: `GET /api/alerts` (filtros
  status/severity/limit), `GET /api/alerts/{id}`, `PATCH /api/alerts/{id}/status`
  (ciclo de status com `closedAt`), `GET /api/playbooks`, `GET /api/playbooks/{id}`
  e `GET /api/dashboard/summary`. Testes de serviço (status/filtros/summary).
- **Tarefa 9 — Dashboard e alertas (frontend)**: telas `/dashboard`, `/alerts` e
  `/alerts/:id` (Vue 3) consumindo as APIs da Tarefa 8 — cartões de resumo, lista
  com filtros, detalhe com playbook recomendado e troca de status. Store Pinia
  `stores/alerts.ts`. Fecha o fluxo vertical completo da Regra 1.
- **Tarefa 9.1 — Polimento visual**: design system sóbrio de console SOC/SIEM
  (`src/assets/main.css` com tokens; barra de navegação superior em `App.vue`;
  botões, painéis, badges, tabelas e formulários padronizados; severidade/status
  por cor). Apenas estilo — sem mudança de regras, backend, APIs ou banco.
- **Tarefa 10A — Regras de detecção 2–7**: implementadas as classes de regra
  restantes em `backend/SocLite.Api/Detection/` (`AdminLoginAfterHoursRule`,
  `PrivilegedUserCreatedRule`, `CriticalServiceStoppedRule`, `RepeatedAccessDeniedRule`,
  `MalwareDetectedRule`, `LargeDataTransferRule`), registradas no DI. A Regra 2 usa
  `BusinessHoursPolicy` (fuso `SOCLITE_BUSINESS_TIMEZONE`, seg–sex 08:00–18:00,
  ADR-006); a Regra 4 só dispara em ativo High/Critical. `dedupKey` por regra:
  eventos discretos (3, 6, 7) usam o id do evento (sem supressão indevida); condições
  contínuas (2 por dia, 4 por ativo/serviço, 5 por janela) deduplicam por entidade.
  Supressão segue centralizada no `RuleEngine` (ADR-007). Testes xUnit cobrindo
  disparo, não-disparo, threshold, `Enabled=false`, supressão e timezone. **Sem**
  alteração de modelo/migration ou seed; simulador e frontend ficam para outra tarefa.
  Mergeada na main via PR #9.
- **Tarefa 10B — Simulador de eventos de demo**: script
  `scripts/simulate-demo-events.sh` (Bash + curl + jq) que envia eventos para
  `POST /api/events` com `X-Api-Key`, reproduzindo os 7 cenários de
  `docs/DEMO_SCENARIOS.md` e validando `alertsCreated` por cenário (PASS/FAIL), com
  resumo do dashboard e links do frontend ao final. Usa `RUN_ID` único por execução
  (sufixo em `username` e em `rawData.service`) para evitar falso FAIL por supressão
  de duplicados ao rodar repetidamente. A API key vem de `SOCLITE_INGESTION_API_KEY`
  (ou `--api-key-file`) e **nunca** é impressa/gravada/colocada na URL. Documentado em
  `scripts/README.md`. **Sem** alteração de backend, frontend, motor de regras,
  migrations, seed ou modelo de dados. Mergeada na main via PR #10.
- **Tarefa 10C — Roteiro/checklist da demo final**: novo documento
  `docs/DEMO_ROTEIRO.md` com objetivo, checklist pré-demo, comandos reproduzíveis
  (subir ambiente, healthcheck, simulador), roteiro de apresentação de 5–8 min
  (problema → solução → demo ao vivo → arquitetura → fechamento), encerramento e
  troubleshooting. Correção documental pontual em `docs/API_SPEC.md` (formato real de
  `dedupKey`, de `|` para `:`). Apenas documentação — **sem** alteração de backend,
  frontend, motor de regras, script simulador, migrations, seed ou modelo. Encerra o
  Marco 5.

### Pós-MVP 0.1

- **Tarefa 11 — Manual do SOC Lite**: `docs/MANUAL_SOC_LITE.md` e guias de
  instalação, usuário, operação de SOC, segurança/limitações e roadmap. Mergeada via
  PR #13.
- **Tarefa 12A — API de gestão de regras**: `GET /api/rules`,
  `GET/PUT /api/rules/{id}` com validação (FluentValidation + regras de negócio:
  limiar/janela só nas regras de contagem, playbook existente), coluna `UpdatedAt`
  (migration `AddDetectionRuleUpdatedAt`), `name`/`eventType` somente leitura e
  ADR-008 (alteração aberta enquanto não há autenticação). 15 testes novos (59/59).
  PR #15.
- **Tarefa 12B — Tela de regras**: `/rules` no frontend (lista + painel de edição
  com validação no cliente e confirmação ao desligar), link na barra superior e na
  Home, barra de navegação rolável no celular. Documentação de uso atualizada.
  Empilhada sobre a 12A.

## O que já funciona

- Subir todo o ambiente com `docker compose up --build`.
- Healthcheck da API (`GET /api/health`).
- Banco modelado e migrado automaticamente no startup.
- Seed garante dados iniciais (idempotente — rodar várias vezes não duplica).
- CRUD completo de ativos via API e pela tela `/assets`.
- Ingestão e listagem de eventos (`/api/events`), com `POST` protegido por API key.
- Motor de regras com a Regra 1 (múltiplas falhas de login) gerando alerta `High`
  com supressão de duplicados; `alertsCreated` na resposta do `POST /api/events`.
- APIs de alertas (listar/detalhar/atualizar status), playbooks e
  `GET /api/dashboard/summary`.
- Frontend de dashboard e alertas (`/dashboard`, `/alerts`, `/alerts/:id`) com
  troca de status e playbook recomendado — fluxo vertical da Regra 1 completo.
- Motor de regras completo (Regras 1–7) com supressão por `dedupKey`.
- Simulador de demo (`scripts/simulate-demo-events.sh`) que dispara e valida os
  cenários das 7 regras (PASS/FAIL), idempotente entre execuções.
- Roteiro/checklist completo da demo em `docs/DEMO_ROTEIRO.md`.
- Gestão das regras sem deploy: tela `/rules` e `GET/PUT /api/rules` (Tarefa 12).

## O que ainda não existe

- Ingestão visual de eventos (tela de envio de eventos no frontend).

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

## Como rodar o simulador de demo

Com o ambiente no ar e a API key configurada (a mesma do backend):

```bash
SOCLITE_INGESTION_API_KEY=sua-chave ./scripts/simulate-demo-events.sh
```

Dispara e valida os cenários das 7 regras (PASS/FAIL), imprime o resumo do dashboard
e os links do frontend. Pode ser rodado várias vezes (idempotente). Detalhes em
`scripts/README.md`.

## Roadmap (pós-MVP 0.1)

O MVP 0.1 está **encerrado**; não há tarefa pendente dentro do escopo do MVP. As
evoluções abaixo já estão fora do escopo inicial (ver `docs/ROADMAP.md` e a seção
*Fora do escopo inicial* de `CLAUDE.md`) e podem ser priorizadas conforme a demanda:

- Tela de **ingestão visual de eventos** no frontend.
- ~~**Gestão de regras pela UI**~~ — entregue na Tarefa 12.
- Alinhar o exemplo de `GET /api/dashboard/summary` em `docs/API_SPEC.md` com todos
  os campos reais retornados (`totalAlerts`, `alertsByStatus`, `latestAlerts`, etc.).
- Itens de roadmap mais amplos (autenticação de usuário, notificações, coleta real
  de logs, etc.) — todos previstos como **fora do MVP inicial**.

Antes de qualquer evolução, ensaiar a apresentação com
[`docs/DEMO_ROTEIRO.md`](DEMO_ROTEIRO.md).

O plano completo está em [`docs/IMPLEMENTATION_PLAN.md`](IMPLEMENTATION_PLAN.md).

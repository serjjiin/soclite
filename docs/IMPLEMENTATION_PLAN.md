# Plano de Implementação — SOC Lite MVP 0.1

Ordem **oficial** das tarefas do MVP 0.1, conforme decidido pelo conselho técnico.
A estratégia é **fatia vertical**: entregar primeiro o fluxo completo da Regra 1
(falhas de login) e depois incrementar as demais regras e telas.

Cada tarefa só é considerada pronta segundo a "Definição de pronto" do `CLAUDE.md`
(compila sem erros, endpoint/tela funcional, validação básica, documentada, com
instrução de teste manual).

## Decisões de arquitetura aplicáveis

- ADR-001 — Monólito síncrono.
- ADR-002 — Motor de regras híbrido (parâmetros no banco, lógica em código).
- ADR-003 — Avaliação de regras síncrona no request.
- ADR-004 — API key na ingestão; autenticação de usuário fora do MVP.
- ADR-005 — Modelagem de eventos/alertas (UUID, enums string, `jsonb`, `dedupKey`).
- ADR-006 — Timezone de negócio configurável.
- ADR-007 — Supressão de alertas duplicados.
- ADR-008 — Gestão de regras pela API sem autenticação, até existir login (pós-MVP).

## Ordem das tarefas

### 1. Scaffold backend/frontend/docker
Estrutura inicial: projeto ASP.NET Core 8 Web API (com pastas `Domain`, `Data`,
`Dtos`, `Validators`, `Services`, `Detection`, `Controllers`), projeto Vue 3 +
TypeScript (Vite, Vue Router, Pinia, Axios) e `docker-compose.yml`
(postgres + backend + frontend) com healthcheck e `.env.example`.
Endpoint `GET /api/health`. Sem regras, sem CRUD, sem telas de negócio.

### 2. Domínio + EF Core + PostgreSQL
Entidades e enums (`Asset`, `SecurityEvent`, `DetectionRule`, `Alert`, `Playbook`),
`AppDbContext`, primeira migration, conexão com Postgres validada no Docker.
Aplicar ADR-005 (UUID, enums string, `rawData` jsonb, `dedupKey` no `Alert`).

### 3. Seed de ativos, playbooks e regras
Carga inicial: ativos de exemplo, os 6 playbooks (`docs/PLAYBOOKS.md`) e as 7
regras de detecção (`docs/DETECTION_RULES.md`) na tabela `DetectionRule` com
`enabled`, `threshold` e `timeWindowMinutes`. Garante demo nunca começar vazia.

### 4. CRUD de Assets no backend
`GET/POST/PUT/DELETE /api/assets` com validação (FluentValidation), enums fechados
(`type`, `criticality`).

### 5. Tela de Assets no frontend
Listar, cadastrar, editar e remover ativos, consumindo a API de assets.

### 6. Ingestão de eventos com API key
`POST /api/events` e `GET /api/events`, validação de payload, enums fechados,
proteção por `X-Api-Key` (ADR-004), persistência. Ainda **sem** regras —
apenas o serviço de ingestão. Resposta com `eventId` e `alertsCreated` (0 por ora).

### 7. Motor de regras com Regra 1 e supressão de duplicados
Interface `IDetectionRule` + `RuleEngine` (ADR-002), avaliação síncrona no request
(ADR-003). Implementar a **Regra 1** (mais de 5 `LoginFailed` por `username` em
10 minutos → alerta `High`) com **supressão de duplicados** via `dedupKey`
(ADR-007). Índices de suporte em `SecurityEvent`. Testes unitários do motor.

### 8. API de alertas e playbooks
`GET /api/alerts`, `GET /api/alerts/{id}`, `PATCH /api/alerts/{id}/status`,
`GET /api/playbooks`, `GET /api/playbooks/{id}`, e `GET /api/dashboard/summary`.

### 9. Dashboard, lista de alertas, detalhe e troca de status
Frontend: dashboard com cartões (total de eventos, alertas abertos, críticos, por
severidade, últimos eventos/alertas), lista de alertas, detalhe do alerta com
playbook recomendado e troca de status até o encerramento (fluxo vertical completo).

### 10. Demais regras, simulador, README e preparação da demo
Implementar as outras 6 regras (Regras 2–7), criar o **script simulador** em
`scripts/` (incluindo o disparo de 6 falhas de login), atualizar o `README.md` com
instruções de execução e teste, e validar os cenários de `docs/DEMO_SCENARIOS.md`.

## Marcos

- **Marco 1 (Tarefas 1–3)**: ambiente sobe, banco modelado e populado.
- **Marco 2 (Tarefas 4–5)**: gestão de ativos ponta a ponta.
- **Marco 3 (Tarefas 6–7)**: ingestão + primeira detecção com deduplicação.
- **Marco 4 (Tarefas 8–9)**: fluxo vertical completo da Regra 1 demonstrável.
- **Marco 5 (Tarefa 10)**: catálogo completo de regras + demo reproduzível.

## Fora do escopo do MVP 0.1

Conforme `CLAUDE.md` e `docs/ROADMAP.md`: agente Windows, coleta real de syslog,
machine learning, SIEM externo, EDR, bloqueio automático de conta, multi-tenant,
permissões avançadas/RBAC, threat intel, relatórios PDF e integrações de
notificação (e-mail/Telegram/Slack).

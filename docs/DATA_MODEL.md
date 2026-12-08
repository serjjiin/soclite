# Modelo de Dados — SOC Lite

Modelo alinhado às decisões de arquitetura. Veja:
[ADR-002](adr/ADR-002-motor-de-regras-hibrido.md),
[ADR-005](adr/ADR-005-modelagem-eventos-alertas.md),
[ADR-006](adr/ADR-006-timezone-configuravel.md),
[ADR-007](adr/ADR-007-supressao-alertas-duplicados.md).

## Convenções gerais

- **Identificadores**: todas as entidades usam **UUID** como chave primária.
- **Enums**: `eventType`, `severity`, `criticality` e `status` são armazenados como
  **string** no PostgreSQL, validados contra conjuntos fechados.
- **Datas/hora**: armazenadas em **UTC**. A conversão para o horário de negócio
  ocorre apenas na avaliação de regras sensíveis a horário (ADR-006).
- **Lógica das regras**: permanece **no código** (uma classe por regra). A tabela
  `DetectionRule` guarda apenas metadados/parâmetros configuráveis (ADR-002).

## Asset

- id — UUID (PK)
- name — string
- type — string/enum (Server, Workstation, Application, Database, Firewall, Router, Other)
- ipAddress — string
- hostname — string
- criticality — string/enum (Low, Medium, High, Critical)
- owner — string
- createdAt — timestamp (UTC)

## SecurityEvent

- id — UUID (PK)
- assetId — UUID (FK → Asset, **opcional**: nem todo evento mapeia a um ativo conhecido)
- eventType — string/enum (LoginFailed, LoginSuccess, AdminLogin, AdminUserCreated, AccessDenied, ServiceStopped, MalwareDetected, LargeDataTransfer)
- username — string (opcional)
- sourceIp — string (opcional)
- severity — string/enum (Low, Medium, High, Critical)
- message — string
- rawData — **jsonb** (dados crus/variáveis; tratar como não confiável)
- occurredAt — timestamp (UTC)
- createdAt — timestamp (UTC)

Índices sugeridos para as regras de janela (ADR-003):
`(username, eventType, occurredAt)` e `(sourceIp, eventType, occurredAt)`.

## DetectionRule

Metadados configuráveis; a lógica de avaliação fica no código (ADR-002).

- id — UUID (PK)
- name — string
- description — string
- eventType — string/enum (tipo de evento que a regra observa)
- severity — string/enum (severidade do alerta gerado)
- threshold — int (opcional; usado por regras de contagem, ex.: > 5)
- timeWindowMinutes — int (opcional; janela das regras de contagem)
- enabled — bool (liga/desliga a regra sem recompilar)
- recommendedPlaybookId — UUID (FK → Playbook, opcional)
- createdAt — timestamp (UTC)
- updatedAt — timestamp (UTC, opcional; última alteração pela gestão de regras —
  ADR-008)

`name` e `eventType` não são editáveis pela API: o seed casa a regra pelo nome e o
`RuleEngine` casa a classe de avaliação pelo tipo de evento.

## Alert

- id — UUID (PK)
- ruleId — UUID (**FK → DetectionRule**; vínculo é a fonte de verdade)
- ruleName — string (**snapshot denormalizado** do nome da regra na criação)
- title — string (**snapshot denormalizado**, legível e auto-explicativo)
- description — string
- severity — string/enum (Low, Medium, High, Critical)
- status — string/enum (Open, InAnalysis, Contained, Resolved, FalsePositive)
- assetId — UUID (FK → Asset, opcional; **denormalizado** para exibição)
- username — string (opcional; **denormalizado** para exibição)
- sourceIp — string (opcional; **denormalizado** para exibição)
- dedupKey — string (**chave de supressão** de duplicados; ex.: derivada de
  `ruleId` + `username`/`sourceIp` — ver ADR-007)
- recommendedPlaybookId — UUID (**FK → Playbook, opcional**)
- createdAt — timestamp (UTC)
- closedAt — timestamp (UTC, opcional)

Regra de criação (ADR-007): antes de criar um alerta, verifica-se se já existe um
alerta com a mesma `dedupKey` em estado ativo (`Open`/`InAnalysis`) dentro da janela
da regra; em caso afirmativo, nenhum novo alerta é criado.

## Playbook

- id — UUID (PK)
- key — string (identificador estável, ex.: "multiple-failed-logins"; usado no seed
  para vincular regras a playbooks)
- title — string
- description — string
- steps — texto/lista de passos
- createdAt — timestamp (UTC)

## Relações (resumo)

- `SecurityEvent.assetId` → `Asset.id` (opcional)
- `DetectionRule.recommendedPlaybookId` → `Playbook.id` (opcional)
- `Alert.ruleId` → `DetectionRule.id` (vínculo de verdade)
- `Alert.recommendedPlaybookId` → `Playbook.id` (opcional)
- `Alert.assetId` → `Asset.id` (opcional, denormalizado)

> Princípio de simplicidade (ADR-005): um evento, um alerta, um playbook recomendado
> por alerta. Sem herança e sem tabelas de junção no MVP.

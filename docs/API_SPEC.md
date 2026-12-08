# Guia de API — SOC Lite

Referência consolidada da API REST do SOC Lite. Base URL local:
`http://localhost:8080`. Faz parte da documentação principal — ver o
[Manual do SOC Lite](MANUAL_SOC_LITE.md).

- Enums (`type`, `criticality`, `eventType`, `severity`, `status`) trafegam como
  **string** e são validados contra conjuntos fechados (ADR-005).
- Datas em **UTC** (ISO-8601).
- A **leitura** (`GET`) é aberta no MVP; apenas a **ingestão** (`POST /api/events`)
  exige API key (ver abaixo e [Segurança e limitações](SEGURANCA_E_LIMITACOES.md)).
  A gestão de regras (`PUT /api/rules/{id}`) também é aberta até existir login
  (ADR-008).

## Autenticação — `X-Api-Key`

A ingestão de eventos é protegida por API key (ADR-004). Envie o header
**`X-Api-Key`** com o valor de `SOCLITE_INGESTION_API_KEY` (definido no `.env`):

```bash
curl -X POST http://localhost:8080/api/events \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $SOCLITE_INGESTION_API_KEY" \
  -d '{ ... }'
```

- Sem o header ou com chave inválida → **401** (a chave esperada nunca é exposta).
- As demais rotas (`GET`, `PATCH /api/alerts/{id}/status`, `PUT /api/rules/{id}`)
  não exigem chave no MVP.

## Health

### GET /api/health
Indicadores de saúde e configuração.

```bash
curl http://localhost:8080/api/health
```

```json
{
  "status": "ok",
  "service": "SocLite.Api",
  "timeUtc": "2026-06-19T12:00:00Z",
  "businessTimezone": "America/Sao_Paulo",
  "databaseConfigured": true,
  "ingestionApiKeyConfigured": true
}
```

## Assets

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/assets` | Lista ativos. |
| GET | `/api/assets/{id}` | Detalha um ativo. |
| POST | `/api/assets` | Cria um ativo (**201**). |
| PUT | `/api/assets/{id}` | Atualiza um ativo (**200**). |
| DELETE | `/api/assets/{id}` | Remove um ativo (**204**). |

Payload de criação/atualização:

```json
{
  "name": "SRV-APP-01",
  "type": "Server",
  "ipAddress": "192.168.0.10",
  "hostname": "srv-app-01",
  "criticality": "High",
  "owner": "Equipe de TI"
}
```

Exemplos:

```bash
# Listar (inclui os 5 ativos do seed).
curl http://localhost:8080/api/assets

# Criar (201 + corpo com id).
curl -X POST http://localhost:8080/api/assets \
  -H "Content-Type: application/json" \
  -d '{"name":"PC-TESTE-01","type":"Workstation","ipAddress":"192.168.10.50","hostname":"pc-teste-01","criticality":"Medium","owner":"Equipe de TI"}'
```

- `name` é único (case-insensitive). `type` ∈ {Server, Workstation, Application,
  Database, Firewall, Router, Other}; `criticality` ∈ {Low, Medium, High, Critical}.
- Erros: **400** (payload inválido), **404** (id inexistente), **409** (nome
  duplicado).

## Events

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/events` | Lista eventos (mais recentes primeiro). `limit` opcional: padrão 50, máx. 200. |
| GET | `/api/events/{id}` | Detalha um evento. |
| POST | `/api/events` | Recebe um evento. **Requer `X-Api-Key`.** |

Payload de `POST`:

```json
{
  "assetId": "uuid-do-ativo",
  "eventType": "LoginFailed",
  "username": "admin",
  "sourceIp": "192.168.0.55",
  "severity": "Medium",
  "message": "Falha de login para usuário admin",
  "rawData": { "origin": "simulator", "attempt": 1 },
  "occurredAt": "2026-06-19T12:00:00Z"
}
```

Resposta:

```json
{ "eventId": "uuid-do-evento", "alertsCreated": 1 }
```

Exemplo:

```bash
curl -X POST http://localhost:8080/api/events \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $SOCLITE_INGESTION_API_KEY" \
  -d '{
    "eventType": "LoginFailed",
    "username": "admin",
    "sourceIp": "192.168.10.99",
    "severity": "Medium",
    "message": "Falha de login para usuário admin",
    "occurredAt": "2026-06-19T12:00:00Z"
  }'
```

Observações:

- `assetId`, `username`, `sourceIp` e `rawData` são opcionais; se informado,
  `assetId` deve existir. `rawData` é armazenado como `jsonb` (dado **não
  confiável**).
- `eventType` ∈ {LoginFailed, LoginSuccess, AdminLogin, AdminUserCreated,
  AccessDenied, ServiceStopped, MalwareDetected, LargeDataTransfer};
  `severity` ∈ {Low, Medium, High, Critical}.
- `alertsCreated` reflete os alertas gerados pelo motor de regras (0 ou 1) — ver
  [Regras de detecção](DETECTION_RULES.md).
- Erros: **401** (sem/`X-Api-Key` inválida), **400** (enum fora do conjunto,
  `sourceIp` malformado, `message` vazio, `occurredAt` ausente ou >5 min no futuro,
  `assetId` inexistente), **404** (`GET /api/events/{id}` inexistente).

## Alerts

Campos do alerta (`AlertResponse` — usado em lista e detalhe; ver
[Modelo de dados](DATA_MODEL.md), ADR-005 e ADR-007):

```json
{
  "id": "uuid-do-alerta",
  "ruleId": "uuid-da-regra",
  "ruleName": "Múltiplas falhas de login",
  "title": "Múltiplas falhas de login para o usuário admin",
  "description": "Mais de 5 falhas de login em 10 minutos.",
  "severity": "High",
  "status": "Open",
  "dedupKey": "rule:<ruleId>:username:admin",
  "assetId": "uuid-do-ativo",
  "assetName": "SRV-APP-01",
  "username": "admin",
  "sourceIp": "192.168.0.55",
  "recommendedPlaybookId": "uuid-do-playbook",
  "recommendedPlaybookKey": "multiple-failed-logins",
  "recommendedPlaybookTitle": "Multiple failed logins",
  "createdAt": "2026-06-19T12:01:00Z",
  "closedAt": null
}
```

`ruleId` é o vínculo de verdade (FK → DetectionRule); `ruleName` e `title` são
snapshots denormalizados. `dedupKey` suporta a supressão de duplicados (ADR-007):
string com segmentos separados por `:`, composta por `rule:{ruleId}` mais a entidade
relevante à regra — ex.: `:username:{username}` (Regra 1), `:user:`/`:ip:`
(Regras 2 e 5), `:asset:{assetId}` (Regra 4) ou `:event:{eventId}` (Regras 3, 6, 7).
Ver [Regras de detecção](DETECTION_RULES.md).

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/alerts` | Lista alertas. Filtros opcionais: `status`, `severity`, `limit`. |
| GET | `/api/alerts/{id}` | Detalha um alerta. |
| PATCH | `/api/alerts/{id}/status` | Atualiza o status. |

```bash
# Listar (mais recentes primeiro) e filtrar.
curl http://localhost:8080/api/alerts
curl "http://localhost:8080/api/alerts?status=Open&severity=High&limit=20"

# Detalhar.
curl http://localhost:8080/api/alerts/<id>

# Atualizar status.
curl -X PATCH http://localhost:8080/api/alerts/<id>/status \
  -H "Content-Type: application/json" -d '{"status":"InAnalysis"}'
```

- `status` ∈ {Open, InAnalysis, Contained, Resolved, FalsePositive}.
- Mudar para `Resolved`/`FalsePositive` preenche `closedAt` (UTC); voltar para
  `Open`/`InAnalysis`/`Contained` limpa o `closedAt`.
- Erros: **400** (status/filtro inválido), **404** (alerta inexistente).

## Playbooks

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/playbooks` | Lista os playbooks (6 no seed). |
| GET | `/api/playbooks/{id}` | Detalha um playbook (com os steps; **404** se não existir). |

```bash
curl http://localhost:8080/api/playbooks
curl http://localhost:8080/api/playbooks/<id>
```

## Dashboard

### GET /api/dashboard/summary
Indicadores básicos para o dashboard.

```bash
curl http://localhost:8080/api/dashboard/summary
```

Resposta (campos reais de `DashboardSummaryResponse`):

```json
{
  "totalEvents": 156,
  "totalAlerts": 18,
  "openAlerts": 7,
  "inAnalysisAlerts": 3,
  "containedAlerts": 1,
  "resolvedAlerts": 6,
  "falsePositiveAlerts": 1,
  "criticalAlerts": 2,
  "highAlerts": 3,
  "eventsLast24h": 56,
  "alertsLast24h": 9,
  "alertsBySeverity": { "Low": 2, "Medium": 4, "High": 3, "Critical": 2 },
  "alertsByStatus": {
    "Open": 7, "InAnalysis": 3, "Contained": 1,
    "Resolved": 6, "FalsePositive": 1
  },
  "latestAlerts": [ /* até 5 AlertResponse (ver seção Alerts) */ ]
}
```

As chaves de `alertsBySeverity` e `alertsByStatus` são os nomes dos enums.
`latestAlerts` traz os 5 alertas mais recentes no formato `AlertResponse`.

## Detection Rules

Gestão das regras de detecção (Tarefa 12). A lógica de cada regra continua no código
(ADR-002); a API edita só os parâmetros guardados no banco. A alteração vale a partir
do **próximo evento**, sem reiniciar nada. Ver [Regras de detecção](DETECTION_RULES.md).

> **Sem autenticação até existir login** (ADR-008): quem alcança a API pode desligar
> ou afrouxar uma regra. Ver [Segurança e limitações](SEGURANCA_E_LIMITACOES.md).

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/rules` | Lista as regras (7 no seed). |
| GET | `/api/rules/{id}` | Detalha uma regra (**404** se não existir). |
| PUT | `/api/rules/{id}` | Atualiza os campos editáveis de uma regra. |

Resposta (`DetectionRuleResponse`, usado em lista e detalhe):

```json
{
  "id": "uuid-da-regra",
  "name": "Múltiplas falhas de login",
  "description": "Mais de 5 falhas de login do mesmo usuário em 10 minutos.",
  "eventType": "LoginFailed",
  "severity": "High",
  "threshold": 5,
  "timeWindowMinutes": 10,
  "enabled": true,
  "usesThresholdAndWindow": true,
  "recommendedPlaybookId": "uuid-do-playbook",
  "recommendedPlaybookTitle": "Multiple failed logins",
  "createdAt": "2026-06-18T13:59:00Z",
  "updatedAt": null
}
```

- `usesThresholdAndWindow` diz se a regra usa `threshold` e `timeWindowMinutes`. Só as
  Regras 1 (falhas de login) e 5 (acesso negado) usam; nas demais os dois vêm `null`.
- `updatedAt` é a data da última alteração pela API (`null` enquanto a regra mantém
  os valores do seed).
- `name` e `eventType` são **somente leitura**.

### PUT /api/rules/{id}

Substitui todos os campos editáveis de uma vez:

```bash
curl -X PUT http://localhost:8080/api/rules/<id> \
  -H "Content-Type: application/json" \
  -d '{
        "description": "Mais de 3 falhas de login do mesmo usuário em 10 minutos.",
        "severity": "High",
        "enabled": true,
        "threshold": 3,
        "timeWindowMinutes": 10,
        "recommendedPlaybookId": "uuid-do-playbook"
      }'
```

| Campo | Regra de validação |
|-------|--------------------|
| `description` | Obrigatória, até 500 caracteres. |
| `severity` | Obrigatória, ∈ {Low, Medium, High, Critical}. |
| `enabled` | Obrigatório (`true`/`false`). `false` faz o motor ignorar a regra. |
| `threshold` | Entre 1 e 1000. Obrigatório se `usesThresholdAndWindow`; senão, `null`. |
| `timeWindowMinutes` | Entre 1 e 1440. Obrigatório se `usesThresholdAndWindow`; senão, `null`. |
| `recommendedPlaybookId` | Opcional. Precisa existir; `null` remove o playbook. |

- Resposta **200** com a regra atualizada.
- Erros: **400** (`ValidationProblem` com o campo rejeitado em `errors`), **404**
  (regra inexistente).
- A alteração não muda alertas já criados: vale só para os próximos eventos.

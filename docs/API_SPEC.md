# API Spec — SOC Lite

## Assets

### GET /api/assets
Lista ativos cadastrados.

### GET /api/assets/{id}
Detalha um ativo.

### POST /api/assets
Cria um ativo.

Payload:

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

### PUT /api/assets/{id}
Atualiza um ativo.

### DELETE /api/assets/{id}
Remove um ativo.

## Events

### GET /api/events
Lista eventos recebidos.

### POST /api/events
Recebe um evento de segurança.

Payload:

Requer header `X-Api-Key` (ver ADR-004).

```json
{
  "assetId": "uuid-do-ativo",
  "eventType": "LoginFailed",
  "username": "admin",
  "sourceIp": "192.168.0.55",
  "severity": "Medium",
  "message": "Falha de login para usuário admin",
  "rawData": {
    "origin": "simulator",
    "attempt": 1
  },
  "occurredAt": "2026-06-02T18:30:00Z"
}
```

Observações:
- `assetId` é opcional (nem todo evento mapeia a um ativo conhecido).
- `eventType` e `severity` são validados contra conjuntos fechados (enums).
- `rawData` é armazenado como `jsonb` e tratado como dado não confiável.

Resposta esperada:

```json
{
  "eventId": "uuid-do-evento",
  "alertsCreated": 1
}
```

## Alerts

Campos principais do alerta (ver `DATA_MODEL.md`, ADR-005 e ADR-007):

```json
{
  "id": "uuid-do-alerta",
  "ruleId": "uuid-da-regra",
  "ruleName": "Múltiplas falhas de login",
  "title": "Múltiplas falhas de login para o usuário admin",
  "description": "Mais de 5 falhas de login em 10 minutos.",
  "severity": "High",
  "status": "Open",
  "assetId": "uuid-do-ativo",
  "username": "admin",
  "sourceIp": "192.168.0.55",
  "dedupKey": "rule:<ruleId>:username:admin",
  "recommendedPlaybookId": "uuid-do-playbook",
  "createdAt": "2026-06-10T12:01:00Z",
  "closedAt": null
}
```

`ruleId` é o vínculo de verdade (FK → DetectionRule); `ruleName` e `title` são
snapshots denormalizados. `assetId`, `username` e `sourceIp` são denormalizados
para exibição. `dedupKey` suporta a supressão de duplicados (ADR-007): é uma string
com segmentos separados por `:`, composta por `rule:{ruleId}` mais a entidade
relevante à regra. Os segmentos variam por regra — ex.: `:username:{username}`
(Regra 1), `:user:`/`:ip:` (Regras 2 e 5), `:asset:{assetId}` (Regra 4) ou
`:event:{eventId}` (Regras 3, 6 e 7). Ver `docs/DETECTION_RULES.md` para o conjunto
completo.

### GET /api/alerts
Lista alertas.

### GET /api/alerts/{id}
Detalha um alerta.

### PATCH /api/alerts/{id}/status
Atualiza status do alerta. Valores aceitos: `Open`, `InAnalysis`, `Contained`,
`Resolved`, `FalsePositive`.

Payload:

```json
{
  "status": "InAnalysis"
}
```

## Playbooks

### GET /api/playbooks
Lista playbooks.

### GET /api/playbooks/{id}
Detalha um playbook.

## Detection Rules (referência)

O MVP 0.1 **não expõe endpoint de gestão de regras** (criação/edição via API fica
para o roadmap). As regras são carregadas no seed e a lógica vive no código
(ADR-002). Campos principais da `DetectionRule` (ver `DATA_MODEL.md`):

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
  "recommendedPlaybookId": "uuid-do-playbook"
}
```

## Dashboard

### GET /api/dashboard/summary
Retorna indicadores básicos.

Resposta:

```json
{
  "totalEvents": 156,
  "openAlerts": 7,
  "criticalAlerts": 2,
  "highAlerts": 3,
  "eventsLast24h": 56,
  "alertsBySeverity": {
    "Low": 2,
    "Medium": 4,
    "High": 3,
    "Critical": 2
  }
}
```

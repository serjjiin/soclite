# Escopo do MVP — SOC Lite

## Objetivo

Construir uma primeira versão funcional, simples e demonstrável da ferramenta SOC Lite.

## Funcionalidades incluídas

### 1. Cadastro de ativos

Campos mínimos:

- id
- name
- type
- ipAddress
- hostname
- criticality
- owner
- createdAt

Tipos iniciais:

- Server
- Workstation
- Application
- Database
- Firewall
- Router
- Other

Criticidade:

- Low
- Medium
- High
- Critical

### 2. Recebimento de eventos

Endpoint:

POST /api/events

Campos mínimos:

- assetId
- eventType
- username
- sourceIp
- message
- rawData
- occurredAt

Tipos de evento iniciais:

- LoginFailed
- LoginSuccess
- AdminLogin
- AdminUserCreated
- AccessDenied
- ServiceStopped
- MalwareDetected
- LargeDataTransfer

### 3. Motor de regras

Regras iniciais:

- Mais de 5 falhas de login do mesmo usuário em 10 minutos.
- Login administrativo fora do horário comercial.
- Criação de usuário privilegiado.
- Serviço crítico parado em ativo de alta criticidade.
- Acesso negado repetido.
- Transferência incomum de dados.
- Malware detectado.

### 4. Alertas

Campos mínimos (ver `DATA_MODEL.md` e ADR-005/ADR-007):

- id (UUID)
- ruleId (FK → DetectionRule; vínculo de verdade)
- ruleName (snapshot denormalizado)
- title (snapshot denormalizado)
- description
- severity
- status
- assetId (denormalizado, opcional)
- username (denormalizado, opcional)
- sourceIp (denormalizado, opcional)
- dedupKey (supressão de duplicados)
- recommendedPlaybookId (FK → Playbook, opcional)
- createdAt
- closedAt

Status:

- Open
- InAnalysis
- Contained
- Resolved
- FalsePositive

### 5. Dashboard

Deve mostrar:

- total de eventos;
- alertas abertos;
- alertas críticos;
- alertas por severidade;
- últimos eventos;
- últimos alertas.

### 6. Playbooks

Playbooks iniciais:

- Multiple failed logins
- Admin login after hours
- Privileged user created
- Malware detected
- Large data transfer
- Critical service stopped

Cada playbook deve ter:

- title
- description
- steps

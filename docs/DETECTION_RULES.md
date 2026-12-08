# Regras de Detecção — SOC Lite

As 7 regras do MVP. O motor é **híbrido** (ADR-002): a lógica vive em código (uma
classe por `eventType`, em `backend/SocLite.Api/Detection/`) e os parâmetros
(severidade, `threshold`, `timeWindowMinutes`, `enabled`, playbook) ficam na tabela
`DetectionRule` (criados pelo seed). Cada evento dispara **no máximo uma** regra; a
supressão de duplicados é centralizada no `RuleEngine` (ADR-007). Ver
[Guia operacional de SOC](GUIA_OPERACAO_SOC.md) e [Modelo de dados](DATA_MODEL.md).

> **Ajuste sem deploy.** Severidade, `enabled`, playbook recomendado, descrição e —
> nas Regras 1 e 5 — `threshold`/`timeWindowMinutes` podem ser alterados pela tela
> **Regras** (`/rules`) ou por `PUT /api/rules/{id}` (ver [Guia de API](API_SPEC.md)).
> O motor relê os parâmetros a cada evento, então a mudança vale **a partir do
> próximo evento**. `name` e `eventType` são somente leitura. Os valores da tabela
> abaixo são os **padrões do seed**; o seed não sobrescreve regras já existentes.
> Atenção: sem autenticação, essa alteração fica aberta a quem alcança a API
> (ADR-008, [Segurança e limitações](SEGURANCA_E_LIMITACOES.md)).

## Resumo (valores padrão do seed)

| # | Regra | `eventType` | Severidade | Condição | `dedupKey` | Playbook |
|---|-------|-------------|-----------|----------|------------|----------|
| 1 | Múltiplas falhas de login | `LoginFailed` | High | > 5 por `username` em 10 min (dispara na **6ª**) | `rule:{id}:username:{u}` | Multiple failed logins |
| 2 | Login admin fora do horário | `AdminLogin` | High | Fora de seg–sex 08:00–18:00 no fuso de negócio | `rule:{id}:user:{u}:date:{data}` | Admin login after hours |
| 3 | Criação de usuário privilegiado | `AdminUserCreated` | Critical | Sempre | `rule:{id}:event:{eventId}` | Privileged user created |
| 4 | Serviço crítico parado | `ServiceStopped` | High | Ativo High/Critical | `rule:{id}:asset:{assetId}[:service:{svc}]` | Critical service stopped |
| 5 | Acesso negado repetido | `AccessDenied` | Medium | > 10 por `username`/`sourceIp` em 15 min (dispara na **11ª**) | `rule:{id}:user:{u}` ou `:ip:{ip}` | — (sem playbook) |
| 6 | Malware detectado | `MalwareDetected` | Critical | Sempre | `rule:{id}:event:{eventId}` | Malware detected |
| 7 | Transferência incomum de dados | `LargeDataTransfer` | High | Sempre | `rule:{id}:event:{eventId}` | Large data transfer |

> **Eventos discretos** (3, 6, 7) usam o id do evento na `dedupKey` — cada ocorrência
> gera um alerta (sem supressão indevida). **Condições contínuas** (2 por dia, 4 por
> ativo/serviço, 5 por janela) deduplicam por entidade enquanto o alerta estiver
> `Open`/`InAnalysis`; após `Resolved`/`FalsePositive`, uma nova condição reabre o
> alerta. Regras desabilitadas (`enabled = false`) nunca disparam.

---

## Regra 1 — Múltiplas falhas de login

- **eventType:** `LoginFailed` · **Severidade:** High
- **Condição:** mais de 5 eventos para o **mesmo `username`** em 10 minutos.
- **dedupKey:** `rule:{id}:username:{username}`
- **Dispara quando:** chega a **6ª** falha do mesmo usuário dentro da janela de
  10 min e não há alerta ativo com a mesma `dedupKey`.
- **NÃO dispara quando:** ≤ 5 falhas na janela; evento sem `username`; já existe
  alerta ativo (`Open`/`InAnalysis`) para o usuário (supressão).
- **Alerta:** "Múltiplas falhas de login para o usuário {username}".

Exemplo de evento (repetir 6× variando `attempt`/`occurredAt` na janela):

```json
{ "eventType": "LoginFailed", "username": "admin", "sourceIp": "192.168.10.99",
  "severity": "Medium", "message": "Falha de login", "occurredAt": "2026-06-19T12:00:00Z" }
```

## Regra 2 — Login administrativo fora do horário comercial

- **eventType:** `AdminLogin` · **Severidade:** High
- **Condição:** horário fora de **segunda a sexta, 08:00 (inclusive) às 18:00
  (exclusive)** no fuso de negócio `SOCLITE_BUSINESS_TIMEZONE` (ADR-006); fins de
  semana contam como fora do expediente.
- **dedupKey:** `rule:{id}:user:{username}:date:{data-local}` (um alerta por
  administrador por dia); sem username, recai sobre o IP e, por fim, o id do evento.
- **Dispara quando:** `AdminLogin` ocorre fora da janela comercial.
- **NÃO dispara quando:** o `occurredAt` cai dentro de seg–sex 08:00–18:00 no fuso
  de negócio; já há alerta ativo para o admin no mesmo dia.
- **Alerta:** "Login administrativo fora do horário comercial".

```json
{ "eventType": "AdminLogin", "username": "root", "sourceIp": "192.168.10.5",
  "severity": "Medium", "message": "Login administrativo", "occurredAt": "2026-06-20T15:00:00Z" }
```

## Regra 3 — Criação de usuário privilegiado

- **eventType:** `AdminUserCreated` · **Severidade:** Critical
- **Condição:** qualquer ocorrência (evento discreto).
- **dedupKey:** `rule:{id}:event:{eventId}` (um alerta por ocorrência).
- **Dispara quando:** chega um evento `AdminUserCreated`.
- **NÃO dispara quando:** a regra está desabilitada. Não há supressão entre eventos
  distintos.
- **Alerta:** "Novo usuário privilegiado criado".

```json
{ "eventType": "AdminUserCreated", "username": "novo-admin", "severity": "High",
  "message": "Usuário privilegiado criado", "occurredAt": "2026-06-19T12:00:00Z" }
```

## Regra 4 — Serviço crítico parado

- **eventType:** `ServiceStopped` · **Severidade:** High
- **Condição:** evento com ativo associado de `criticality` **High** ou **Critical**.
- **dedupKey:** `rule:{id}:asset:{assetId}` e, quando `rawData.service` está
  presente, `:service:{nome}` — uma parada é condição contínua, então um alerta
  cobre repetições da mesma parada; serviços distintos no mesmo ativo não se
  suprimem entre si.
- **Dispara quando:** `ServiceStopped` em ativo High/Critical, sem alerta ativo para
  aquele ativo/serviço.
- **NÃO dispara quando:** evento **sem ativo** associado, ou ativo de criticidade
  Low/Medium; já há alerta ativo para o mesmo ativo/serviço.
- **Alerta:** "Serviço crítico parado em ativo importante".

```json
{ "assetId": "<uuid-de-ativo-High/Critical>", "eventType": "ServiceStopped",
  "severity": "High", "message": "Serviço parou",
  "rawData": { "service": "postgresql" }, "occurredAt": "2026-06-19T12:00:00Z" }
```

## Regra 5 — Acesso negado repetido

- **eventType:** `AccessDenied` · **Severidade:** Medium
- **Condição:** mais de 10 ocorrências para o mesmo `username` (ou, na ausência
  dele, mesmo `sourceIp`) em 15 minutos (dispara na **11ª**).
- **dedupKey:** `rule:{id}:user:{username}` ou `rule:{id}:ip:{sourceIp}`.
- **Dispara quando:** > 10 acessos negados na janela, agrupados por `username`
  (preferencial) ou `sourceIp`.
- **NÃO dispara quando:** ≤ 10 na janela; evento sem `username` **e** sem
  `sourceIp`; já há alerta ativo para a entidade. **Sem playbook dedicado** no seed.
- **Alerta:** "Acessos negados repetidos".

```json
{ "eventType": "AccessDenied", "username": "joao", "sourceIp": "192.168.10.40",
  "severity": "Low", "message": "Acesso negado", "occurredAt": "2026-06-19T12:00:00Z" }
```

## Regra 6 — Malware detectado

- **eventType:** `MalwareDetected` · **Severidade:** Critical
- **Condição:** qualquer ocorrência (evento discreto).
- **dedupKey:** `rule:{id}:event:{eventId}` (um alerta por ocorrência).
- **Dispara quando:** chega um evento `MalwareDetected`.
- **NÃO dispara quando:** a regra está desabilitada.
- **Alerta:** "Possível malware detectado em endpoint ou servidor".

```json
{ "assetId": "<uuid-do-ativo>", "eventType": "MalwareDetected", "severity": "Critical",
  "message": "Malware detectado", "occurredAt": "2026-06-19T12:00:00Z" }
```

## Regra 7 — Transferência incomum de dados

- **eventType:** `LargeDataTransfer` · **Severidade:** High
- **Condição:** qualquer ocorrência (evento discreto). Cita `rawData.destination` na
  descrição quando presente.
- **dedupKey:** `rule:{id}:event:{eventId}` (um alerta por ocorrência).
- **Dispara quando:** chega um evento `LargeDataTransfer`.
- **NÃO dispara quando:** a regra está desabilitada.
- **Alerta:** "Transferência incomum de grande volume de dados".

```json
{ "eventType": "LargeDataTransfer", "username": "carla", "severity": "High",
  "message": "Transferência incomum",
  "rawData": { "destination": "203.0.113.10", "bytes": 5000000000 },
  "occurredAt": "2026-06-19T12:00:00Z" }
```

---

> **Reprodução:** o disparo de todas as regras é validado pelo simulador de
> demonstração (`scripts/simulate-demo-events.sh`) — ver
> [Roteiro de demo](DEMO_ROTEIRO.md) e [Cenários](DEMO_SCENARIOS.md). Nenhum esquema
> de `rawData` é obrigatório (ADR-005); só estados ativos (`Open`/`InAnalysis`)
> suprimem alertas (ADR-007).

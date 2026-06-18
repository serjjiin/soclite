# Regras de Detecção — SOC Lite

## Regra 1 — Múltiplas falhas de login

Condição:

- eventType = LoginFailed
- mesmo username
- mais de 5 ocorrências
- janela de 10 minutos

Severidade: High

Alerta: Múltiplas falhas de login para o usuário {username}

Playbook recomendado: Multiple failed logins

## Regra 2 — Login administrativo fora do horário comercial

Condição:

- eventType = AdminLogin
- horário antes das 08:00 ou a partir das 18:00, **ou** fim de semana

Severidade: High

Alerta: Login administrativo fora do horário comercial

> Decisão de implementação (Tarefa 10A): o horário comercial é **segunda a sexta,
> 08:00 (inclusive) às 18:00 (exclusive)** no fuso de negócio configurável
> `SOCLITE_BUSINESS_TIMEZONE` (ADR-006). Fins de semana contam como fora do
> expediente. `dedupKey` = `rule:{id}:user:{username}:date:{data-local}` (um alerta
> por administrador por dia); sem username, recai sobre o IP e, por fim, sobre o id
> do evento.

## Regra 3 — Criação de usuário privilegiado

Condição:

- eventType = AdminUserCreated

Severidade: Critical

Alerta: Novo usuário privilegiado criado

## Regra 4 — Serviço crítico parado

Condição:

- eventType = ServiceStopped
- ativo com criticality = High ou Critical

Severidade: High

Alerta: Serviço crítico parado em ativo importante

> Decisão de implementação (Tarefa 10A): só dispara quando o evento tem ativo
> associado de criticidade High/Critical (eventos sem ativo ou de baixa criticidade
> não geram alerta). `dedupKey` = `rule:{id}:asset:{assetId}` e, quando `rawData`
> trouxer `service`, `:service:{nome}` — a parada é uma condição contínua, então um
> alerta cobre repetições da mesma parada, mas serviços distintos no mesmo ativo não
> se suprimem entre si.

## Regra 5 — Acesso negado repetido

Condição:

- eventType = AccessDenied
- mesmo username ou sourceIp
- mais de 10 ocorrências
- janela de 15 minutos

Severidade: Medium

Alerta: Acessos negados repetidos

> Decisão de implementação (Tarefa 10A): dispara na **11ª** ocorrência dentro da
> janela. Agrupa preferencialmente por `username` (mais preciso); na ausência de
> username, por `sourceIp`; sem nenhum dos dois, não dispara. `dedupKey` =
> `rule:{id}:user:{username}` ou `rule:{id}:ip:{sourceIp}`. Sem playbook dedicado.

## Regra 6 — Malware detectado

Condição:

- eventType = MalwareDetected

Severidade: Critical

Alerta: Possível malware detectado em endpoint ou servidor

## Regra 7 — Transferência incomum de dados

Condição:

- eventType = LargeDataTransfer

Severidade: High

Alerta: Transferência incomum de grande volume de dados

---

> Decisão de implementação das Regras 3, 6 e 7 (Tarefa 10A): são eventos **discretos**
> (cada ocorrência é um possível incidente distinto). Para não suprimir indevidamente
> eventos críticos, a `dedupKey` usa o id do evento (`rule:{id}:event:{eventId}`),
> garantindo um alerta por ocorrência. A Regra 7 cita `rawData.destination` na
> descrição quando presente; nenhum esquema de `rawData` é obrigatório (ADR-005).
>
> Observação geral: cada evento dispara no máximo uma regra (uma classe de regra por
> `eventType`), e a supressão de duplicados permanece centralizada no `RuleEngine`
> (ADR-007) — só estados ativos (`Open`/`InAnalysis`) suprimem; `Resolved`/
> `FalsePositive` permitem reabrir um novo alerta para a mesma `dedupKey`.

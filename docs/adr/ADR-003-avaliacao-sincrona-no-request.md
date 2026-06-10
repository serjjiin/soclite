# ADR-003 — Avaliação de regras síncrona no request

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Arquiteto, Tech Lead)

## Contexto

No fluxo do SOC Lite, quando um evento chega em `POST /api/events`, o motor de
regras precisa avaliá-lo. Regras com janela de tempo (ex.: "mais de 5 falhas de
login em 10 minutos") exigem consultar o histórico recente de eventos no banco.

A avaliação pode ocorrer:

- **Síncrona**: dentro do mesmo request do `POST /api/events`, antes de responder.
- **Assíncrona**: em background/worker, após persistir o evento.

## Decisão

A avaliação das regras será **síncrona, dentro do request** do `POST /api/events`.
A resposta da API só retorna após persistir o evento, rodar as regras habilitadas
e criar eventuais alertas. A resposta inclui `alertsCreated` (conforme
`docs/API_SPEC.md`).

## Justificativa

- Coerente com o monólito síncrono ([ADR-001](ADR-001-monolito-sincrono.md)).
- Para a demo, é desejável que o alerta exista imediatamente após o evento, sem
  espera por processamento em background.
- O `alertsCreated` na resposta facilita testes manuais e o script simulador.
- Volume do MVP é baixo; o custo de um `COUNT` indexado por request é aceitável.

## Consequências positivas

- Comportamento determinístico e fácil de testar (evento → resposta com alertas).
- Sem necessidade de scheduler, worker ou fila.
- Demonstração e depuração diretas.

## Trade-offs

- O tempo de resposta do `POST /api/events` cresce com a quantidade de regras e o
  tamanho da janela consultada.
- Picos de eventos pressionam o banco no caminho crítico do request.

## Mitigações

- Índices em `SecurityEvent` para consultas de janela, no mínimo
  `(username, eventType, occurredAt)` e `(sourceIp, eventType, occurredAt)`.
- Manter as regras de janela com consultas simples e limitadas pela janela de tempo.
- Reavaliar para processamento assíncrono se/quando entrar coleta real de logs.

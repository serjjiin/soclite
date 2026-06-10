# ADR-001 — Monólito síncrono em vez de pipeline assíncrono

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Arquiteto, Tech Lead, Especialista de Produto)

## Contexto

O SOC Lite precisa receber eventos por API, persistir, avaliar regras de detecção
e gerar alertas. Existe a tentação de modelar isso como um pipeline assíncrono
com fila de mensagens (ex.: RabbitMQ, Kafka) e workers separados, padrão comum em
SIEMs corporativos que processam alto volume.

O MVP 0.1 é um protótipo funcional, demonstrável e acadêmico, com volume baixo de
eventos (simulados) e foco em clareza, simplicidade e capacidade de subir
localmente com `docker compose up`.

## Decisão

O MVP será um **monólito modular síncrono**: um único projeto ASP.NET Core 8 Web API,
com separação por pastas (`Domain`, `Data`, `Dtos`, `Validators`, `Services`,
`Detection`, `Controllers`). O fluxo `ingestão → persistência → motor de regras →
alerta` ocorre dentro do mesmo processo, sem fila e sem workers externos.

## Justificativa

- O `CLAUDE.md` exige código claro em vez de abstrações complexas e escopo
  incremental.
- O volume do MVP não justifica mensageria.
- Menos peças móveis = demo mais confiável e menor superfície de falha ao vivo.
- Reduz drasticamente o tempo até o primeiro fluxo end-to-end funcionando.

## Consequências positivas

- Setup local simples (apenas Postgres + backend + frontend no Docker Compose).
- Depuração e testes mais fáceis: tudo no mesmo processo.
- Curva de aprendizado baixa para quem avaliar o projeto.

## Trade-offs

- A avaliação síncrona das regras acopla o tempo de resposta do `POST /api/events`
  à execução das regras (ver [ADR-003](ADR-003-avaliacao-sincrona-no-request.md)).
- Escalabilidade horizontal limitada — aceitável no MVP, mas será revisitado se o
  roadmap evoluir para coleta real de logs (versão 0.2+).
- Picos de eventos podem pressionar o banco; mitigado por índices e baixo volume
  esperado.

## Revisão futura

Reabrir esta decisão se entrar coleta real de logs ou ingestão de alto volume.

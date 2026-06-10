# ADR-006 — Timezone de negócio configurável

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Arquiteto, Especialista SOC/SIEM)

## Contexto

A Regra 2 ("login administrativo fora do horário comercial") depende de comparar o
horário do evento com uma janela de expediente (ex.: antes das 08:00 ou depois das
18:00). Eventos chegam com `occurredAt` em UTC (ISO 8601, ver `docs/API_SPEC.md`).

Comparar diretamente em UTC com horários de negócio gera falsos positivos e falsos
negativos para usuários em fusos diferentes de UTC — no Brasil, tipicamente
`America/Sao_Paulo` (UTC-3).

## Decisão

Introduzir um **timezone de negócio configurável por variável de ambiente**
(ex.: `SOCLITE_BUSINESS_TIMEZONE=America/Sao_Paulo`). As regras sensíveis a horário
convertem `occurredAt` (UTC) para esse fuso antes de avaliar a janela de expediente.

A janela de horário comercial (início/fim) também deve ser configurável (parâmetros
da regra no banco, conforme [ADR-002](ADR-002-motor-de-regras-hibrido.md)), com
padrão 08:00–18:00.

## Justificativa

- Evita resultados incorretos da regra de horário comercial.
- Mantém o armazenamento em UTC (boa prática) e converte apenas na avaliação.
- Permite adaptar a ferramenta a diferentes empresas/fusos sem recompilar.

## Consequências positivas

- Regra de horário comercial correta para o contexto brasileiro por padrão.
- Configuração flexível por ambiente.
- Armazenamento permanece padronizado em UTC.

## Trade-offs

- Conversão de fuso adiciona uma pequena complexidade na avaliação da regra.
- Dependência da disponibilidade do banco de fusos (tz database) no container.
- Não trata, no MVP, cenários multi-fuso simultâneos (uma única empresa/fuso).

## Revisão futura

Se o produto evoluir para multi-tenant, o timezone passa a ser atributo por
tenant/organização em vez de configuração global.

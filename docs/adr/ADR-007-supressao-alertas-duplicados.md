# ADR-007 — Supressão de alertas duplicados

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Especialista SOC/SIEM, Produto, Tech Lead)

## Contexto

Regras com janela de tempo (ex.: "mais de 5 falhas de login em 10 minutos") são
avaliadas a cada novo evento ([ADR-003](ADR-003-avaliacao-sincrona-no-request.md)).
Sem controle, o 6º evento dispara um alerta, e o 7º, 8º, 9º... dentro da mesma
janela disparariam novos alertas para a mesma condição — poluindo o dashboard e
prejudicando a demonstração.

## Decisão

Implementar **supressão de alertas duplicados** baseada em uma **`dedupKey`** e em
uma janela de supressão:

- A `dedupKey` identifica a condição de forma estável, composta tipicamente por
  `ruleId` + entidade afetada (`username` e/ou `sourceIp`).
- Antes de criar um alerta, o sistema verifica se já existe um alerta com a mesma
  `dedupKey` em estado **ativo** (`Open` ou `InAnalysis`) dentro da janela da regra.
- Se existir, **não cria** um novo alerta (opcionalmente, pode atualizar contador/
  timestamp do alerta existente — fora do escopo obrigatório do MVP).

## Justificativa

- É o item de maior impacto na qualidade percebida do produto e da demo.
- Reproduz comportamento real de SIEMs (deduplicação/agrupamento de alertas).
- Evita "tempestade de alertas" para uma única ocorrência.

## Consequências positivas

- Dashboard limpo: uma condição = um alerta enquanto estiver ativa.
- Demonstração convincente do disparo único da regra.
- Base para futura correlação/agrupamento mais sofisticado.

## Trade-offs

- Definir corretamente a `dedupKey` por regra exige cuidado (granularidade certa:
  nem ampla demais a ponto de mascarar incidentes distintos, nem estreita demais a
  ponto de duplicar).
- Alertas resolvidos/falsos positivos devem permitir reabertura de nova condição
  futura (a supressão considera apenas estados ativos).

## Revisão futura

Evoluir para agrupamento com contador de ocorrências e "última vista" no alerta, e
políticas de supressão configuráveis por regra.

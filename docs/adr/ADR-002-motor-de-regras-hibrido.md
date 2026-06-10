# ADR-002 — Motor de regras híbrido (metadados no banco, lógica em código)

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Arquiteto, Especialista SOC/SIEM, Professor)

## Contexto

Há uma inconsistência entre dois documentos existentes:

- `docs/ARCHITECTURE.md` afirma: "o motor de regras começa fixo no backend".
- `docs/DATA_MODEL.md` define a entidade `DetectionRule` com `conditionType`,
  `threshold`, `timeWindowMinutes`, `enabled` — o que sugere regras configuráveis
  no banco.

Existem três abordagens possíveis para o motor de regras:

1. **Hardcoded**: lógica e parâmetros fixos no código.
2. **Configurável no banco**: um motor genérico interpreta regras armazenadas.
3. **Híbrido**: parâmetros no banco, lógica de avaliação em código.

A opção 2 (motor genérico de regras) é poderosa, mas representa over-engineering
para um MVP com 7 regras conhecidas.

## Decisão

Adotar o modelo **híbrido**:

- **No banco (`DetectionRule`)**: metadados e parâmetros ajustáveis —
  `name`, `description`, `severity`, `threshold`, `timeWindowMinutes`,
  `enabled`, `recommendedPlaybookId`.
- **No código**: a lógica de avaliação, com **uma classe por regra** implementando
  uma interface comum (`IDetectionRule`). Cada classe lê seus parâmetros do
  registro correspondente no banco.

## Justificativa

- Resolve a inconsistência ARCHITECTURE × DATA_MODEL de forma coerente.
- Permite ligar/desligar regras (`enabled`) e ajustar limiares/janelas pela UI
  sem recompilar — discurso de "regras configuráveis" válido para o pitch.
- Mantém a lógica tipada e testável em C#, sem construir um interpretador de
  regras genérico.

## Consequências positivas

- Regras podem ser habilitadas/desabilitadas e ter limiares ajustados em runtime.
- Lógica de cada regra é isolada, testável unitariamente e fácil de estender.
- A tabela `DetectionRule` alimenta naturalmente uma futura tela de gestão de regras.

## Trade-offs

- Adicionar uma regra nova com lógica nova exige código (não é 100% data-driven).
  Aceitável: o catálogo de regras do MVP é fechado e conhecido.
- É preciso manter sincronia entre o seed da `DetectionRule` e as classes de
  avaliação (mitigado por convenção de chave/identificador da regra).

## Revisão futura

Se o roadmap pedir criação de regras totalmente pela UI sem deploy, avaliar um
motor de expressões mais genérico.

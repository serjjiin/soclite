# ADR-005 — Modelagem de eventos e alertas (jsonb, enums string, UUID)

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Arquiteto, Especialista SOC/SIEM, AppSec)

## Contexto

É necessário modelar `SecurityEvent` e `Alert` de forma simples, legível e
suficiente para o MVP, sem complexidade desnecessária (herança, tabelas de junção,
normalização excessiva). Há também uma inconsistência a resolver: `DATA_MODEL.md`
define `Alert.ruleId`, enquanto `MVP_SCOPE.md` lista `ruleName` no alerta.

## Decisão

**Identificadores**
- Todas as entidades usam **UUID** como chave primária (evita enumeração trivial
  de IDs sequenciais).

**Enums**
- `eventType`, `severity`, `criticality`, `status` são persistidos como **string**
  no PostgreSQL (legível em queries e na demo), validados contra conjuntos fechados.

**SecurityEvent**
- `id`, `assetId?` (opcional — nem todo evento mapeia a um ativo conhecido),
  `eventType`, `username`, `sourceIp`, `severity`, `message`, `occurredAt`,
  `createdAt`, e **`rawData` como `jsonb`** para dados variáveis/não estruturados.

**Alert**
- `Alert.ruleId` (FK para `DetectionRule`) é a **fonte de verdade** do vínculo.
- `ruleName` e `title` são **denormalizados** (snapshot legível no momento da
  criação), imunes a alteração/exclusão posterior da regra.
- `assetId`, `username`, `sourceIp` denormalizados para exibição rápida.
- Inclui **`dedupKey`** para suportar a supressão de duplicados
  (ver [ADR-007](ADR-007-supressao-alertas-duplicados.md)).
- Campos de ciclo de vida: `status`, `severity`, `recommendedPlaybookId`,
  `createdAt`, `closedAt`.

**Regra de simplicidade**
- Um evento, um alerta, um playbook recomendado por alerta. Sem herança e sem
  tabelas de junção no MVP.

## Justificativa

- `jsonb` acomoda payloads heterogêneos sem inchar o schema.
- Enums como string facilitam leitura e depuração na demo.
- UUID reduz risco de IDOR/enumeração.
- Denormalizar `ruleName`/`title` torna o alerta auto-explicativo e resiliente a
  mudanças na regra de origem.

## Consequências positivas

- Schema enxuto e legível.
- Alertas continuam compreensíveis mesmo que a regra mude no futuro.
- Flexibilidade para dados crus sem migrações constantes.

## Trade-offs

- Denormalização exige cuidado para manter o snapshot coerente na criação.
- Enums como string ocupam mais espaço que inteiros (irrelevante no volume do MVP).
- `rawData` livre exige limite de tamanho e tratamento como dado não confiável
  (ver requisitos de validação e renderização segura no frontend).

## Inconsistências resolvidas

- `Alert.ruleId` (DATA_MODEL) vs `ruleName` (MVP_SCOPE): **mantém `ruleId` como FK e
  denormaliza `ruleName`/`title`**.

# Guia Operacional de SOC — SOC Lite

Como **operar** o SOC Lite no dia a dia: do evento ao encerramento do alerta. Para o
uso das telas, ver o [Guia do usuário](GUIA_USUARIO.md); para as regras em detalhe,
[Regras de detecção](DETECTION_RULES.md).

## 1. Fluxo evento → regra → alerta

```
Evento (POST /api/events) → persistência → motor de regras → (supressão) → alerta
```

1. **Evento**: uma fonte (ou o simulador) envia um evento de segurança para
   `POST /api/events` com a `X-Api-Key`.
2. **Persistência**: o backend valida e grava o evento.
3. **Avaliação síncrona**: o `RuleEngine` avalia as regras **habilitadas**. Cada
   evento dispara **no máximo uma** regra (uma classe de regra por `eventType`).
4. **Supressão de duplicados**: antes de criar um alerta, o motor verifica se já
   existe alerta **ativo** (`Open`/`InAnalysis`) com a mesma `dedupKey`. Se existir,
   **nenhum** alerta novo é criado (`alertsCreated: 0`).
5. **Alerta**: caso contrário, cria-se um alerta `Open` com severidade, ativo,
   usuário, IP, regra de origem e playbook recomendado (quando houver).

A resposta da ingestão traz `alertsCreated` (0 ou 1), permitindo automação e
validação (é assim que o simulador confere PASS/FAIL).

## 2. Severidades

Refletem a prioridade de tratamento. Quanto maior, mais urgente:

| Severidade | Uso típico no SOC Lite |
|------------|------------------------|
| **Low** | Sinal de baixo impacto; acompanhamento. |
| **Medium** | Merece triagem (ex.: acessos negados repetidos — Regra 5). |
| **High** | Tratar com prioridade (falhas de login, login fora de horário, serviço crítico parado, exfiltração). |
| **Critical** | Resposta imediata (malware, criação de usuário privilegiado). |

A severidade de cada alerta vem da regra que o gerou (parâmetro configurável no
banco — ADR-002). Ver a tabela completa em [Regras de detecção](DETECTION_RULES.md).

## 3. Ciclo de status do alerta

```
Open → InAnalysis → Contained → Resolved
                              └→ FalsePositive
```

| Status | Significado | Uso |
|--------|-------------|-----|
| **Open** | Recém-criado, ainda não triado. | Estado inicial de todo alerta. |
| **InAnalysis** | Em investigação por um analista. | Sinaliza que alguém assumiu o alerta. |
| **Contained** | Ameaça contida; ainda não encerrada. | Ação de contenção aplicada, aguardando confirmação/limpeza. |
| **Resolved** | Incidente tratado e encerrado. | Preenche `closedAt`. |
| **FalsePositive** | Não era incidente real. | Preenche `closedAt`; ajuda a calibrar regras. |

Notas operacionais:

- `Open` e `InAnalysis` são estados **ativos** e **suprimem** novos alertas com a
  mesma `dedupKey`. `Resolved`/`FalsePositive` **liberam** a `dedupKey`: uma nova
  ocorrência da condição volta a gerar alerta.
- Encerrar (`Resolved`/`FalsePositive`) grava a **data de encerramento**; reabrir
  limpa a data.

## 4. Triagem

Roteiro sugerido ao receber um alerta:

1. **Priorize por severidade** no Dashboard e na lista de Alertas
   (`Critical` → `High` → `Medium` → `Low`).
2. **Abra o detalhe** e leia o contexto: ativo afetado (e sua criticidade),
   usuário, IP de origem, regra que disparou e descrição.
3. **Assuma o alerta**: mude o status para **InAnalysis**.
4. **Siga o playbook recomendado** (quando houver) — ver seção 5.
5. **Decida**: incidente real → trate e leve a `Contained`/`Resolved`; não era
   incidente → `FalsePositive`.
6. **Registre** a conclusão e encerre. Em situações sérias, **escale** conforme o
   playbook.

## 5. Uso de playbooks

Cada alerta pode exibir um **playbook recomendado** com passos de resposta. Os
playbooks são guias de investigação e contenção — siga-os e adapte ao contexto. Os 6
playbooks do MVP estão em [Playbooks](PLAYBOOKS.md):

- Multiple failed logins
- Admin login after hours
- Privileged user created
- Malware detected
- Large data transfer
- Critical service stopped

> A Regra 5 (Acesso negado repetido) não tem playbook dedicado no seed; trate-a com
> as boas práticas gerais abaixo.

## 6. Boas práticas de resposta

- **Não execute ações destrutivas pelo SOC Lite**: ele não bloqueia contas, mata
  processos nem apaga arquivos (decisão de escopo). Ações de contenção são feitas
  **fora** da ferramenta, com aprovação. Os playbooks indicam "se necessário".
- **Documente evidências** antes de remediar (preserve logs e contexto).
- **Confirme com o responsável** pelo ativo/conta antes de tratar como incidente —
  muitos disparos são legítimos (ex.: manutenção planejada parando um serviço).
- **Use o status corretamente** para manter o dashboard fiel e evitar ruído: marque
  `FalsePositive` quando for o caso — isso também ajuda a calibrar limiares.
- **Cuidado com o ruído**: a supressão de duplicados evita repetição enquanto o
  alerta está ativo. Encerrar cedo demais pode reabrir alertas na próxima ocorrência.
- **Eventos discretos** (malware, criação de usuário privilegiado, transferência de
  dados) **não** são suprimidos: cada ocorrência gera um alerta — trate todos.

## 7. Limites operacionais

- Não há **autenticação de usuário** nem **RBAC** no MVP: qualquer pessoa com acesso
  à rede do frontend pode ler e atualizar alertas. Não exponha o ambiente na
  internet pública.
- Eventos chegam apenas por **API/simulador** (sem agente/coleta real).

Ver [Segurança e limitações](SEGURANCA_E_LIMITACOES.md) para o detalhamento e o que
mudaria para produção.

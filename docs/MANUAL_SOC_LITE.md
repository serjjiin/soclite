# Manual do SOC Lite

> Manual de software do **SOC Lite** — visão geral, escopo, operação e índice de
> toda a documentação. Use este documento como ponto de entrada; os detalhes vivem
> nos guias complementares linkados ao final.

- **Versão do produto:** MVP 0.1 (encerrado)
- **Natureza:** projeto acadêmico/portfólio, demonstrável de ponta a ponta
- **Público deste manual:** quem vai instalar, operar, avaliar ou evoluir o SOC Lite

---

## 1. Visão geral

O **SOC Lite** é uma ferramenta web própria de **mini-SIEM** (Security Information
and Event Management simplificado) para **monitoramento básico de eventos de
segurança** e **apoio à resposta a incidentes**. Ele recebe eventos por API, aplica
um motor de regras de detecção, gera alertas priorizados por severidade, suprime
ruído duplicado, recomenda playbooks de resposta e apresenta tudo em um dashboard
operacional.

O projeto **não** é um agregador de ferramentas prontas: não depende de Wazuh,
TheHive, Grafana, Splunk, Elastic ou OpenSearch. Backend, banco, frontend e regras
de detecção são implementação própria, mantida simples e auditável.

## 2. Público-alvo

- **Pequenas e médias empresas** que recebem eventos de segurança mas não têm um
  SOC nem orçamento para um SIEM comercial.
- **Equipes de TI/segurança enxutas** que precisam de detecção, priorização e
  resposta orientada por playbook com pouca infraestrutura.
- **Contexto acadêmico/educacional** de Segurança da Informação: o SOC Lite serve
  como base didática para demonstrar o ciclo *evento → detecção → alerta → resposta*.

## 3. Problema que resolve

Sem um SOC, eventos de segurança (falhas de login, acessos negados, malware,
exfiltração de dados) chegam dispersos e raramente são priorizados. Incidentes
passam despercebidos até virarem crise. O SOC Lite oferece o **essencial de um SOC**
para quem não tem um:

- **Detecção** automática a partir de regras simples e explícitas.
- **Priorização** por severidade (Low → Critical).
- **Redução de ruído** por supressão de alertas duplicados.
- **Resposta orientada** por playbooks recomendados.
- **Rastreabilidade**: cada alerta tem origem, contexto e ciclo de status.

## 4. Principais funcionalidades

- **Cadastro de ativos** (inventário com criticidade) — CRUD via API e tela.
- **Ingestão de eventos por API** protegida por **API key** (`X-Api-Key`).
- **Motor de regras híbrido** com **7 regras de detecção** (lógica em código,
  parâmetros configuráveis no banco).
- **Supressão de duplicados** por `dedupKey` (um alerta por condição ativa).
- **Alertas** com severidade e ciclo de status
  (`Open → InAnalysis → Contained → Resolved`/`FalsePositive`).
- **Playbooks** de resposta recomendados por alerta.
- **Gestão de regras** (pós-MVP 0.1): tela `/rules` e API para ligar/desligar,
  ajustar severidade, limiares/janelas e playbook das regras, sem deploy.
- **Dashboard** com contadores e distribuição por severidade/status.
- **Frontend profissional** (console SOC/SIEM) em Vue 3 + TypeScript.
- **Simulador de eventos** que reproduz e valida os 7 cenários (PASS/FAIL).
- **Roteiro/checklist de demonstração** reproduzível.

## 5. Escopo do MVP 0.1

**Dentro do escopo (implementado):**

- Cadastro de ativos.
- Ingestão de eventos via API com API key.
- Armazenamento de eventos.
- Motor de regras com as 7 regras do MVP.
- Geração automática de alertas com supressão de duplicados.
- Dashboard básico.
- Gestão de status de alertas/incidentes.
- Playbooks de resposta.

**Fora do escopo do MVP** (previstos como roadmap — ver [ROADMAP.md](ROADMAP.md)):

- Agente Windows e coleta real de syslog/logs.
- Machine learning e *threat intelligence* externa.
- Integração com SIEM/EDR externos.
- Bloqueio automático de conta ou ações destrutivas.
- Multi-tenant e sistema avançado de permissões (RBAC).
- Relatórios em PDF e integrações de notificação (e-mail/Telegram/Slack).

## 6. Limitações conhecidas

O SOC Lite é um **MVP acadêmico/demonstrativo**. Antes de qualquer uso além de
laboratório, conheça as limitações (detalhadas em
[SEGURANCA_E_LIMITACOES.md](SEGURANCA_E_LIMITACOES.md)):

- **Sem autenticação de usuário** no frontend e na leitura das APIs (`GET`) —
  apenas a **ingestão** (`POST /api/events`) exige API key. A **alteração de regras**
  (`PUT /api/rules/{id}`) também é aberta (ADR-008).
- **Sem RBAC** (controle de acesso por papel).
- **Sem agente/coleta real** de eventos: eventos chegam pela API ou pelo simulador.
- Avaliação de regras **síncrona** no request de ingestão (adequada ao volume de um
  MVP, não a alto throughput).
- **Não enviar dados pessoais reais** no ambiente de demonstração.

## 7. Fluxo operacional

```
Fonte de eventos / simulador
        │  POST /api/events (X-Api-Key)
        ▼
   Validação + persistência  ──►  PostgreSQL
        │
        ▼
   Motor de regras (RuleEngine, síncrono)
        │  regra acionada?
        ├── não ──► fim (alertsCreated: 0)
        └── sim ──► supressão por dedupKey
                        │ já existe alerta ativo?
                        ├── sim ──► não cria (alertsCreated: 0)
                        └── não ──► cria Alert (Open)  (alertsCreated: 1)
                                        │
                                        ▼
                          Dashboard / Lista de alertas
                                        │
                                        ▼
                     Analista: triagem → playbook → ciclo de status
```

Em texto:

1. A API recebe um evento em `POST /api/events` (autenticado por `X-Api-Key`).
2. O backend valida e salva o evento.
3. O motor de regras avalia o evento e o histórico recente.
4. Se uma regra é acionada **e** não há alerta duplicado ativo, um alerta é criado
   (`Open`).
5. O frontend mostra os alertas no dashboard e na lista de alertas.
6. O analista faz a triagem, segue o playbook recomendado e atualiza o status até o
   encerramento (`Resolved` ou `FalsePositive`).

## 8. Guias complementares

| Guia | Conteúdo |
|------|----------|
| [Instalação e execução](INSTALACAO.md) | Pré-requisitos, `.env`, Docker Compose, portas, healthcheck, parada. |
| [Guia do usuário](GUIA_USUARIO.md) | Uso das telas: Home, Ativos, Dashboard, Alertas, Detalhe, playbook e Regras. |
| [Guia operacional de SOC](GUIA_OPERACAO_SOC.md) | Fluxo evento→regra→alerta, triagem, status, severidades, boas práticas. |
| [Guia de API](API_SPEC.md) | Endpoints, `X-Api-Key`, payloads e exemplos de `curl`. |
| [Regras de detecção](DETECTION_RULES.md) | As 7 regras: condição, severidade, `dedupKey`, quando dispara e exemplos. |
| [Modelo de dados](DATA_MODEL.md) | Entidades, enums, relações e supressão de duplicados. |
| [Arquitetura](ARCHITECTURE.md) | Componentes, fluxo e decisões (ADRs). |
| [Playbooks](PLAYBOOKS.md) | Os 6 playbooks de resposta e seus passos. |
| [Roteiro de demo](DEMO_ROTEIRO.md) · [Cenários](DEMO_SCENARIOS.md) | Checklist, comandos, apresentação de 5–8 min e troubleshooting. |
| [Segurança e limitações](SEGURANCA_E_LIMITACOES.md) | API key, limitações do MVP e o que mudaria para produção. |
| [Roadmap](ROADMAP.md) | Próximos passos pós-MVP 0.1. |
| [Status atual](STATUS_ATUAL.md) · [Plano](IMPLEMENTATION_PLAN.md) | Checkpoint do projeto e ordem das tarefas/marcos. |

> As decisões de arquitetura estão registradas como ADRs em [`adr/`](adr/).

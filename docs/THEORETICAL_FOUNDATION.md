# Fundamentação Teórica — SOC Lite

Fundamentação técnica curta para apoiar a documentação e o pitch acadêmico. Não é
uma revisão bibliográfica: é o vínculo entre o que o SOC Lite faz e os conceitos
consagrados de operações de segurança, resposta a incidentes, governança e
proteção de dados.

## 1. SOC Lite e o conceito de SIEM

Um **SIEM** (Security Information and Event Management) centraliza eventos de
múltiplas fontes, normaliza, correlaciona por regras e gera alertas para apoiar a
detecção e a resposta. Os blocos clássicos são: **coleta**, **normalização**,
**correlação/regras**, **alertas** e **visualização**.

O SOC Lite implementa uma versão **simplificada e própria** desses blocos:

| Bloco de SIEM        | Como o SOC Lite implementa                                   |
|----------------------|--------------------------------------------------------------|
| Coleta               | `POST /api/events` (ingestão por API, protegida por API key) |
| Normalização         | Modelo `SecurityEvent` com `eventType` em conjunto fechado   |
| Correlação / regras  | Motor de regras híbrido (parâmetros no banco, lógica em C#)  |
| Alertas              | Entidade `Alert` com severidade, status e deduplicação       |
| Visualização         | Dashboard básico e gestão de alertas no frontend Vue         |

O SOC Lite **não pretende substituir** um SIEM corporativo (Wazuh, Splunk, Elastic).
A proposta é didática e focada em PMEs: uma ferramenta própria, simples e
demonstrável, que ensina e exercita os fundamentos sem a complexidade operacional
de uma stack pesada.

## 2. Resposta a incidentes

O SOC Lite apoia a **resposta a incidentes** ao transformar eventos dispersos em
alertas acionáveis e ao oferecer **playbooks** que orientam o tratamento. Cada
alerta carrega um playbook recomendado, conectando detecção e ação.

A referência conceitual é o ciclo de tratamento de incidentes consolidado em guias
como o **NIST SP 800-61 (Computer Security Incident Handling Guide)**, que organiza
o trabalho em preparação, detecção e análise, contenção/erradicação/recuperação e
atividade pós-incidente (lições aprendidas).

## 3. Ciclo de triagem, contenção, erradicação, recuperação e lições aprendidas

O fluxo de status de alerta do SOC Lite materializa esse ciclo:

| Fase do ciclo            | Status / artefato no SOC Lite                                |
|--------------------------|--------------------------------------------------------------|
| Detecção / Triagem       | Alerta criado em `Open`; analista avalia e move p/ `InAnalysis` |
| Contenção                | Status `Contained`; playbook orienta isolar/limitar o impacto |
| Erradicação              | Passos do playbook (remover ameaça, revogar acesso, etc.)    |
| Recuperação              | Retorno à normalidade; alerta caminha para `Resolved`         |
| Lições aprendidas        | Encerramento como `Resolved` ou `FalsePositive` + evidências  |

Os playbooks (`docs/PLAYBOOKS.md`) descrevem, em passos, as ações de cada fase —
sempre **assistidas pelo analista**, nunca automáticas/destrutivas (decisão de
escopo do MVP). Os status `Resolved` e `FalsePositive` registram o desfecho,
sustentando a etapa de lições aprendidas.

## 4. Governança de segurança

O SOC Lite contribui para a governança de segurança da informação ao oferecer:

- **Visibilidade**: inventário de **ativos** com criticidade e centralização de
  eventos — pré-requisito para qualquer programa de segurança.
- **Rastreabilidade**: histórico de eventos e alertas com timestamps e status.
- **Processo**: playbooks padronizam a resposta, reduzindo dependência de
  conhecimento tácito.
- **Priorização por risco**: severidade dos alertas e criticidade dos ativos
  orientam onde agir primeiro.

Esses elementos se alinham ao espírito de frameworks de governança e gestão de
segurança (família ISO/IEC 27001 e funções "Detectar/Responder" do NIST
Cybersecurity Framework), em escala adequada a pequenas e médias empresas.

## 5. Proteção de dados e LGPD (contexto brasileiro)

PMEs frequentemente tratam **dados pessoais** (clientes, pacientes, alunos) sem um
SOC ou CSIRT. A **LGPD (Lei nº 13.709/2018)** impõe deveres relevantes para o
contexto do SOC Lite:

- **Segurança e prevenção** (art. 46–49): medidas técnicas e administrativas para
  proteger dados pessoais. Monitorar eventos e responder a incidentes é uma dessas
  medidas.
- **Comunicação de incidentes** (art. 48): o controlador deve comunicar à ANPD e
  aos titulares incidentes que possam acarretar risco ou dano relevante. A trilha
  de alertas/evidências do SOC Lite apoia essa obrigação.

O SOC Lite reforça esse vínculo de forma prática:

- O playbook **Large data transfer** prevê avaliar impacto em **dados pessoais ou
  sensíveis** e **acionar o responsável por proteção de dados** (DPO/encarregado).
- A trilha de eventos e o ciclo de status fornecem **evidências** úteis à
  caracterização e comunicação de incidentes.

> Observação de escopo: o MVP usa apenas **dados simulados**, que não devem
> representar dados pessoais reais (ver `docs/SECURITY_REQUIREMENTS.md`).
> Classificação de dados pessoais e relatórios de governança estão previstos no
> roadmap (versão 0.3).

## 6. Síntese para o pitch

O SOC Lite demonstra, em escala reduzida e com código próprio, o ciclo completo de
**detecção → alerta → resposta orientada por playbook → encerramento**, conectando
fundamentos de SIEM, resposta a incidentes (NIST SP 800-61), governança
(ISO 27001 / NIST CSF) e proteção de dados (LGPD) a uma necessidade concreta das
pequenas e médias empresas brasileiras.

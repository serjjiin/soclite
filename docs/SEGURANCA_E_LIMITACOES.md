# Segurança e Limitações — SOC Lite

Modelo de segurança do MVP, limitações conhecidas e o que mudaria para um uso em
produção. Complementa os princípios de [Requisitos de Segurança](SECURITY_REQUIREMENTS.md)
e o [Manual do SOC Lite](MANUAL_SOC_LITE.md).

> **Natureza do projeto:** o SOC Lite é um **MVP acadêmico/demonstrativo**. As
> escolhas abaixo são adequadas a laboratório e portfólio — **não** a um ambiente de
> produção exposto.

## 1. Modelo de segurança do MVP

### API key na ingestão

- A ingestão de eventos (`POST /api/events`) é protegida por **API key** enviada no
  header **`X-Api-Key`** (ADR-004). A chave é definida em
  `SOCLITE_INGESTION_API_KEY` (no `.env`).
- Requisição sem a chave ou com chave inválida recebe **401**. A chave esperada
  **nunca** é exposta na resposta nem em logs.
- A **leitura** das APIs (`GET /api/events`, `/api/alerts`, `/api/assets`,
  `/api/playbooks`, `/api/rules`, `/api/dashboard/summary`) e as telas do frontend
  são **abertas** no MVP (sem login).
- A **gestão de regras** (`PUT /api/rules/{id}`) também é aberta até existir login
  (ADR-008). Mitigações: só os parâmetros da regra são editáveis, a validação é
  fechada e cada regra guarda a data da última alteração (`updatedAt`).

### Não vazar segredos

- **Não** comite o `.env` (está no `.gitignore`); use `.env.example` como modelo.
- Use **credenciais de desenvolvimento** no ambiente local.
- A API key **não** deve ser passada como argumento literal de linha de comando (ela
  vaza no histórico do shell e em `ps`). O simulador a lê de variável de ambiente ou
  de `--api-key-file` (ver [`scripts/README.md`](../scripts/README.md)).
- **Não** envie dados pessoais reais em eventos de demonstração.

### Validação e ausência de ações destrutivas

- A API valida entradas (enums fechados, IP, campos obrigatórios, `occurredAt` não
  muito no futuro) — ver [Guia de API](API_SPEC.md).
- O `rawData` dos eventos é tratado como **dado não confiável** (armazenado como
  `jsonb`, sem esquema imposto).
- O SOC Lite **não** executa ações automáticas destrutivas: não bloqueia contas, não
  mata processos, não apaga arquivos. A resposta é orientada por playbook e
  executada fora da ferramenta.

## 2. Limitações conhecidas do MVP

- **Sem autenticação de usuário**: o frontend e a leitura das APIs não exigem login.
- **Sem RBAC**: não há papéis/permissões; quem acessa pode ler e mudar status de
  qualquer alerta.
- **Regras alteráveis sem login** (ADR-008): quem alcança a API pode **desligar ou
  afrouxar uma regra** e o SOC Lite para de detectar aquela ameaça, sem aviso no
  dashboard. O `updatedAt` registra quando a regra mudou, mas não quem mudou nem o
  valor anterior.
- **Sem agente/coleta real**: eventos chegam apenas pela API ou pelo simulador. Não
  há coleta de syslog, agente Windows nem ingestão de logs do SO.
- **Sem multi-tenant**: uma única organização/contexto por instância.
- **Avaliação síncrona**: as regras são avaliadas no próprio request de ingestão —
  simples e adequado ao volume de um MVP, não a alto throughput.
- **Sem threat intelligence/ML**: detecção é baseada apenas nas 7 regras explícitas.
- **Sem notificações/integrações** (e-mail, Telegram, Slack, webhooks) nem
  relatórios em PDF.
- **Catálogo de regras fechado**: é possível ajustar as 7 regras (ligar/desligar,
  severidade, limiar, janela, playbook), mas criar uma regra nova exige código
  (a lógica vive no código — ADR-002).
- **Dados de demonstração**: o seed e o simulador usam dados fictícios.

Essas limitações são intencionais e estão alinhadas à seção *Fora do escopo inicial*
do `CLAUDE.md` e ao [Roadmap](ROADMAP.md).

## 3. Uso educacional / demonstração

O SOC Lite destina-se a **laboratório, ensino e portfólio**: demonstrar o ciclo
*evento → detecção → alerta → resposta* de ponta a ponta. **Não** o exponha na
internet pública nem o utilize como SOC de produção sem as mudanças abaixo.

## 4. O que mudaria para produção

Caminho de evolução, caso o SOC Lite saísse do contexto demonstrativo (itens também
refletidos no [Roadmap](ROADMAP.md)):

| Área | MVP atual | Para produção |
|------|-----------|---------------|
| **Autenticação** | Apenas API key na ingestão; leitura aberta. | Login de usuário (ex.: OIDC/JWT) em todo o frontend e nas APIs de leitura. |
| **Autorização** | Sem papéis. | RBAC (analista, gestor, admin) com escopos de ação. |
| **Segredos** | `.env` local. | Cofre de segredos (Vault/KMS), rotação de chaves e múltiplas API keys por fonte. |
| **Transporte** | HTTP local. | HTTPS/TLS obrigatório, atrás de proxy reverso. |
| **Coleta** | API/simulador. | Agentes/coletores reais (syslog, logs do SO), ingestão em lote (JSON/CSV). |
| **Processamento** | Síncrono no request. | Fila/worker assíncrono para alto volume. |
| **Auditoria** | Logs básicos de operação. | Trilha de auditoria de quem mudou o quê (alertas, regras). |
| **Resiliência** | Compose local, volume único. | Backups, alta disponibilidade, observabilidade (métricas/tracing). |
| **Hardening** | Credenciais de dev. | Revisão de segurança, *rate limiting*, gestão de CORS por ambiente. |

## Referências

- [ADR-004 — API key na ingestão](adr/ADR-004-api-key-na-ingestao.md) (autenticação de
  usuário fora do MVP).
- [Requisitos de Segurança](SECURITY_REQUIREMENTS.md).
- [Roadmap](ROADMAP.md).

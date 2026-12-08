# SOC Lite

SOC Lite é uma ferramenta web funcional para monitoramento básico de eventos de segurança e apoio à resposta a incidentes em pequenas e médias empresas.

O objetivo do projeto é criar um mini-SIEM simplificado, próprio, sem depender de ferramentas como Wazuh, TheHive, Grafana ou Splunk. A ferramenta deve receber eventos por API, aplicar regras de detecção simples, gerar alertas, exibir um dashboard e orientar a resposta por playbooks.

## 📚 Documentação

O ponto de entrada da documentação é o **[Manual do SOC Lite](docs/MANUAL_SOC_LITE.md)**.
Guias principais:

| Guia | Conteúdo |
|------|----------|
| [Manual do SOC Lite](docs/MANUAL_SOC_LITE.md) | Visão geral, escopo, limitações, fluxo e índice geral. |
| [Instalação e execução](docs/INSTALACAO.md) | Pré-requisitos, `.env`, Docker, portas, healthcheck. |
| [Guia do usuário](docs/GUIA_USUARIO.md) | Uso das telas (Home, Ativos, Dashboard, Alertas, detalhe). |
| [Guia operacional de SOC](docs/GUIA_OPERACAO_SOC.md) | Fluxo evento→regra→alerta, triagem, status, boas práticas. |
| [Guia de API](docs/API_SPEC.md) | Endpoints, `X-Api-Key`, payloads e exemplos de `curl`. |
| [Regras de detecção](docs/DETECTION_RULES.md) | As 7 regras: condição, `dedupKey`, quando dispara e exemplos. |
| [Segurança e limitações](docs/SEGURANCA_E_LIMITACOES.md) | API key, limitações do MVP e caminho para produção. |
| [Roteiro de demo](docs/DEMO_ROTEIRO.md) | Checklist, comandos e apresentação de 5–8 min. |
| [Roadmap](docs/ROADMAP.md) | Próximos passos pós-MVP. |

> As seções abaixo detalham, em formato cronológico por tarefa, como cada parte foi
> construída e testada. Para uso e operação do produto, comece pelo
> [Manual do SOC Lite](docs/MANUAL_SOC_LITE.md).

## Objetivos do MVP

- Cadastrar ativos monitorados.
- Receber eventos de segurança por API.
- Armazenar eventos em banco de dados.
- Aplicar regras simples de detecção.
- Gerar alertas com severidade e status.
- Exibir dashboard básico.
- Exibir playbooks de resposta por tipo de alerta.
- Permitir atualização do status do alerta.

## Stack sugerida

- Backend: ASP.NET Core 8 Web API
- Banco: PostgreSQL
- Frontend: Vue 3 + TypeScript
- Deploy local: Docker Compose

## Fluxo principal

1. Um evento de segurança chega via API.
2. O evento é salvo no banco.
3. O motor de regras avalia se há condição suspeita.
4. Se uma regra for acionada, um alerta é criado.
5. O alerta aparece no dashboard.
6. O usuário analisa o alerta e segue o playbook recomendado.
7. O status do alerta é atualizado até o encerramento.

## Escopo inicial

Este projeto é um MVP acadêmico/portfólio. Ele deve ser simples, funcional e demonstrável.

## Como rodar localmente

Pré-requisitos: Docker e Docker Compose.

1. Copie as variáveis de ambiente de exemplo e ajuste se necessário:

   ```bash
   cp .env.example .env
   ```

2. Suba o ambiente (PostgreSQL + backend + frontend):

   ```bash
   docker compose up --build
   ```

   O backend só inicia após o PostgreSQL ficar saudável (healthcheck).

Serviços expostos:

- Backend (API): http://localhost:8080
- Frontend (Vue): http://localhost:5173
- PostgreSQL: localhost:5432

Para parar:

```bash
docker compose down
```

## Como testar o healthcheck

- Via navegador/cURL na API:

  ```bash
  curl http://localhost:8080/api/health
  ```

  Resposta esperada (exemplo):

  ```json
  {
    "status": "ok",
    "service": "SocLite.Api",
    "timeUtc": "2026-06-10T12:00:00Z",
    "businessTimezone": "America/Sao_Paulo",
    "databaseConfigured": true,
    "ingestionApiKeyConfigured": true
  }
  ```

- Via frontend: abra http://localhost:5173. A página inicial chama `GET /api/health`
  e mostra se a API está **online**, além dos indicadores de configuração.

## Como validar as tabelas no PostgreSQL

As migrations são aplicadas automaticamente na inicialização do backend
(`db.Database.Migrate()`), após o Postgres ficar saudável. Para conferir que o
schema foi criado:

```bash
# Lista as tabelas do banco (use as credenciais do seu .env).
docker exec -it soclite-postgres psql -U soclite -d soclite -c "\dt"
```

Tabelas esperadas: `Assets`, `SecurityEvents`, `DetectionRules`, `Alerts`,
`Playbooks` e o controle de migrations `__EFMigrationsHistory`.

```bash
# Confirma que a migration InitialCreate foi registrada.
docker exec -it soclite-postgres psql -U soclite -d soclite \
  -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory";'
```

## Como validar o seed inicial

Na inicialização, o backend aplica as migrations e roda um **seed idempotente**
(ativos de exemplo, 6 playbooks e 7 regras de detecção). Rodar o backend várias
vezes **não** duplica os dados.

```bash
# Contagens esperadas: 5 ativos, 6 playbooks, 7 regras.
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT (SELECT COUNT(*) FROM "Assets")          AS assets,
         (SELECT COUNT(*) FROM "Playbooks")       AS playbooks,
         (SELECT COUNT(*) FROM "DetectionRules")  AS rules;'

# Lista os ativos.
docker exec -it soclite-postgres psql -U soclite -d soclite \
  -c 'SELECT "Name", "Type", "Criticality" FROM "Assets" ORDER BY "Name";'

# Lista os playbooks.
docker exec -it soclite-postgres psql -U soclite -d soclite \
  -c 'SELECT "Key", "Title" FROM "Playbooks" ORDER BY "Key";'

# Lista as regras e o playbook recomendado vinculado (NULL = sem playbook).
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT r."Name", r."EventType", r."Severity", r."Threshold",
         r."TimeWindowMinutes", p."Key" AS playbook
  FROM "DetectionRules" r
  LEFT JOIN "Playbooks" p ON p."Id" = r."RecommendedPlaybookId"
  ORDER BY r."Name";'
```

Para confirmar a idempotência, reinicie o backend e rode novamente a contagem —
os números devem permanecer 5 / 6 / 7:

```bash
docker compose restart backend
```

## Como testar o CRUD de Assets (via curl)

A API de ativos vive em `/api/assets`. Enums (`type`, `criticality`) trafegam como
string. Nomes de ativo são únicos (case-insensitive).

```bash
# Listar (inclui os 5 ativos do seed).
curl http://localhost:8080/api/assets

# Criar um ativo (retorna 201 + corpo com id).
curl -X POST http://localhost:8080/api/assets \
  -H "Content-Type: application/json" \
  -d '{"name":"PC-TESTE-01","type":"Workstation","ipAddress":"192.168.10.50","hostname":"pc-teste-01","criticality":"Medium","owner":"Equipe de TI"}'

# Buscar por id.
curl http://localhost:8080/api/assets/<id>

# Atualizar (200).
curl -X PUT http://localhost:8080/api/assets/<id> \
  -H "Content-Type: application/json" \
  -d '{"name":"PC-TESTE-01","type":"Workstation","ipAddress":"192.168.10.51","hostname":"pc-teste-01","criticality":"High","owner":"Equipe de Segurança"}'

# Remover (204).
curl -X DELETE http://localhost:8080/api/assets/<id>
```

Códigos de erro:
- `400` — payload inválido (ex.: `type`/`criticality` fora do enum, `ipAddress`
  malformado, `name` vazio); o corpo lista os campos com erro.
- `404` — `GET`/`PUT`/`DELETE` em id inexistente.
- `409` — `POST`/`PUT` com `name` já usado por outro ativo.

## Ingestão de eventos (via curl)

A Tarefa 6 adiciona a ingestão e a listagem de eventos em `/api/events`. A
**ingestão (`POST`) é protegida por API key**: envie o header `X-Api-Key` com o
valor de `SOCLITE_INGESTION_API_KEY` (definido no seu `.env`). A **leitura (`GET`)
fica aberta** no MVP (autenticação de usuário está fora do escopo — ver ADR-004).

> A partir da **Tarefa 7**, o `POST` avalia o motor de regras e o campo
> `alertsCreated` reflete quantos alertas foram gerados (ver seção
> *Motor de regras* abaixo).

```bash
# Listar eventos (mais recentes primeiro). limit opcional: padrão 50, máximo 200.
curl http://localhost:8080/api/events
curl "http://localhost:8080/api/events?limit=20"

# Detalhar um evento por id.
curl http://localhost:8080/api/events/<id>

# Enviar um evento (use um assetId existente de /api/assets e a sua API key).
curl -X POST http://localhost:8080/api/events \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $SOCLITE_INGESTION_API_KEY" \
  -d '{
    "assetId": "<id-de-um-asset-existente>",
    "eventType": "LoginFailed",
    "username": "admin",
    "sourceIp": "192.168.10.99",
    "severity": "Medium",
    "message": "Falha de login para usuário admin",
    "rawData": { "origin": "manual-curl", "attempt": 1 },
    "occurredAt": "2026-06-18T12:00:00Z"
  }'
# Resposta: {"eventId":"<uuid>","alertsCreated":0}
```

`assetId` é opcional; se informado, deve existir. `rawData` é opcional e guardado
como `jsonb` (tratado como dado **não confiável**). Códigos de erro:

- `401` — `POST` sem `X-Api-Key` ou com chave inválida (a chave esperada nunca é
  exposta na resposta nem em logs).
- `400` — payload inválido: `eventType`/`severity` fora do enum, `sourceIp`
  malformado, `message` vazio, `occurredAt` ausente ou muito no futuro (tolerância
  de 5 min), ou `assetId` inexistente.
- `404` — `GET /api/events/{id}` com id inexistente.

## Motor de regras (via curl)

O **motor de regras** (ADR-002/003): após persistir o evento, o `POST /api/events`
avalia as regras habilitadas de forma síncrona e cria alertas. A **Regra 1** é
detalhada abaixo; as **Regras 2–7** estão na seção *Regras 2–7* logo em seguida.

> **Regra 1 — Múltiplas falhas de login**: mais de **5** eventos `LoginFailed` para
> o **mesmo `username`** em **10 minutos** geram **um** alerta `High` (status
> `Open`), com o playbook *Multiple failed logins*. O alerta dispara na **6ª**
> falha. Eventos sem `username` não disparam a regra.

A **supressão de duplicados** (ADR-007) usa uma `dedupKey`
(`rule:{ruleId}:username:{username}`): enquanto existir um alerta **ativo**
(`Open`/`InAnalysis`) com a mesma chave, novas falhas **não** criam alertas novos.

### Simular o disparo

```bash
KEY=$SOCLITE_INGESTION_API_KEY
AID=$(curl -s http://localhost:8080/api/assets | head -c 100) # pegue um id de /api/assets
NOW=$(date -u +%Y-%m-%dT%H:%M:%SZ)

# Envie 6 falhas para o mesmo usuário dentro de 10 min.
for n in $(seq 1 6); do
  curl -s -X POST http://localhost:8080/api/events \
    -H "Content-Type: application/json" -H "X-Api-Key: $KEY" \
    -d "{\"eventType\":\"LoginFailed\",\"username\":\"admin\",\"sourceIp\":\"192.168.10.99\",
         \"severity\":\"Medium\",\"message\":\"Falha $n\",\"occurredAt\":\"$NOW\"}"
  echo
done
# 1ª–5ª respondem "alertsCreated":0; a 6ª responde "alertsCreated":1.
# Uma 7ª falha responde "alertsCreated":0 (suprimida).
```

### Verificar o alerta criado

```bash
# Um único alerta High/Open para o usuário, com playbook recomendado.
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT "Severity", "Status", "RuleName", "Title", "DedupKey"
  FROM "Alerts" ORDER BY "CreatedAt" DESC;'
```

### Regras 2–7

A Tarefa 10A implementa as demais regras (`docs/DETECTION_RULES.md`). Cada classe de
regra observa um `eventType` (uma classe por tipo) e lê seus parâmetros do registro
`DetectionRule` no banco (severidade, limiar, janela, playbook recomendado). Todas
respeitam `Enabled` e criam alertas `Open` passando pela supressão centralizada no
`RuleEngine`. Um evento dispara, no máximo, uma regra.

| # | Regra | eventType | Severidade | Condição | `dedupKey` | Supressão |
|---|-------|-----------|-----------|----------|------------|-----------|
| 2 | Login administrativo fora do horário | `AdminLogin` | High | Fora de seg–sex 08:00–18:00 no fuso de negócio (`SOCLITE_BUSINESS_TIMEZONE`, ADR-006) | `rule:{id}:user:{u}:date:{data-local}` (fallback IP/evento) | 1 por admin por dia |
| 3 | Criação de usuário privilegiado | `AdminUserCreated` | Critical | Sempre | `rule:{id}:event:{eventId}` | nunca (cada criação importa) |
| 4 | Serviço crítico parado | `ServiceStopped` | High | Ativo com criticidade High/Critical | `rule:{id}:asset:{assetId}[:service:{svc}]` | enquanto a parada estiver ativa |
| 5 | Acesso negado repetido | `AccessDenied` | Medium | > 10 em 15 min, por `username` (ou `sourceIp`) | `rule:{id}:user:{u}` ou `:ip:{ip}` | enquanto ativo |
| 6 | Malware detectado | `MalwareDetected` | Critical | Sempre | `rule:{id}:event:{eventId}` | nunca (eventos distintos) |
| 7 | Transferência incomum de dados | `LargeDataTransfer` | High | Sempre | `rule:{id}:event:{eventId}` | nunca (cada transferência) |

Eventos discretos (3, 6, 7) usam o id do evento na `dedupKey` — cada ocorrência gera
um alerta, sem supressão indevida. Eventos com condição contínua (2 por dia, 4 por
ativo/serviço, 5 por janela) deduplicam por entidade enquanto o alerta estiver
`Open`/`InAnalysis`; após `Resolved`/`FalsePositive`, uma nova condição reabre alerta.
A Regra 5 não tem playbook dedicado no seed (`recommendedPlaybookId` nulo).

O disparo de todas as regras é reproduzível com o **simulador de demonstração**
(ver a seção *Simulador de eventos de demonstração* abaixo).

## Alertas, playbooks e dashboard (via curl)

A Tarefa 8 expõe as APIs de **alertas**, **playbooks** e o **resumo de dashboard**.
Não há frontend para isso ainda (entra na Tarefa 9); a leitura é aberta no MVP
(sem autenticação de usuário — ADR-004).

### Alertas

```bash
# Listar alertas (mais recentes primeiro). Filtros opcionais: status, severity, limit.
curl http://localhost:8080/api/alerts
curl "http://localhost:8080/api/alerts?status=Open&severity=High&limit=20"

# Detalhar um alerta (inclui assetName, ruleName e o playbook recomendado).
curl http://localhost:8080/api/alerts/<id>

# Atualizar o status (Open, InAnalysis, Contained, Resolved, FalsePositive).
curl -X PATCH http://localhost:8080/api/alerts/<id>/status \
  -H "Content-Type: application/json" -d '{"status":"InAnalysis"}'
```

Ao mudar o status para `Resolved` ou `FalsePositive`, o `closedAt` é preenchido
(UTC); ao voltar para `Open`/`InAnalysis`/`Contained`, o `closedAt` é limpo.
Códigos de erro: `400` (status/filtro fora do conjunto válido), `404` (alerta
inexistente).

### Playbooks

```bash
curl http://localhost:8080/api/playbooks          # lista os 6 playbooks do seed
curl http://localhost:8080/api/playbooks/<id>     # detalhe com os steps (404 se não existir)
```

### Resumo de dashboard

```bash
curl http://localhost:8080/api/dashboard/summary
```

Retorna contadores básicos: total de eventos/alertas, alertas por status e por
severidade, eventos/alertas nas últimas 24h e os 5 alertas mais recentes
(`latestAlerts`).

## Tela de Assets (frontend)

A Tarefa 5 adiciona **apenas o frontend** do CRUD de Assets (Vue 3 + TypeScript),
consumindo a API `/api/assets` já existente. Não há mudanças de backend, migrations
ou seed.

- **Como acessar:** com o ambiente no ar (`docker compose up --build`), abra
  http://localhost:5173 e clique em **"Gerenciar ativos →"**, ou vá direto a
  http://localhost:5173/assets.

- **Como testar manualmente:**
  1. A lista deve exibir os **5 ativos do seed** (nome, tipo, IP, hostname,
     criticidade, responsável e data de criação).
  2. **Criar** um ativo pelo formulário (`name`, `type`, `criticality` obrigatórios;
     `ipAddress`, `hostname`, `owner` opcionais) — surge mensagem de sucesso e a
     lista recarrega.
  3. **Editar** o ativo criado (botão *Editar* preenche o formulário) e salvar.
  4. **Nome duplicado:** tente criar outro ativo com o mesmo nome → a tela mostra a
     mensagem de conflito (HTTP 409) vinda da API.
  5. **IP inválido** (ex.: `999.1.1.1`): a validação do cliente bloqueia; se passar,
     o backend responde 400 e a mensagem é exibida.
  6. **Remover** o ativo criado (há confirmação antes de excluir).
  7. Confirme que os 5 ativos do seed continuam intactos.

- **Build do frontend** (typecheck + bundle de produção), dentro do container:

  ```bash
  docker compose exec frontend npm run build
  ```

> Esta tarefa adiciona somente a interface de Assets. Ainda **não** existem ingestão
> de eventos, motor de regras, alertas nem dashboard de negócio.

## Dashboard e alertas (frontend)

A Tarefa 9 adiciona as telas de **dashboard** e **alertas** (Vue 3 + TypeScript),
consumindo as APIs da Tarefa 8. Apenas frontend — sem mudanças de backend,
migrations, seed ou docker-compose.

- **Como acessar:** com o ambiente no ar, abra http://localhost:5173 e use os links
  **Dashboard** / **Alertas**, ou vá direto a:
  - **Dashboard:** http://localhost:5173/dashboard
  - **Alertas:** http://localhost:5173/alerts
  - **Detalhe:** http://localhost:5173/alerts/&lt;id&gt; (via botão *Detalhe →*)

- **Como simular um alerta** (dispara a Regra 1) — envie 6 `LoginFailed` para o
  mesmo usuário com a API key (ver a seção *Motor de regras*); na 6ª, surge um alerta
  `High`. Atalho:

  ```bash
  KEY=$SOCLITE_INGESTION_API_KEY; NOW=$(date -u +%Y-%m-%dT%H:%M:%SZ)
  for n in $(seq 1 6); do
    curl -s -X POST http://localhost:8080/api/events \
      -H "Content-Type: application/json" -H "X-Api-Key: $KEY" \
      -d "{\"eventType\":\"LoginFailed\",\"username\":\"admin\",\"severity\":\"Medium\",
           \"message\":\"Falha $n\",\"occurredAt\":\"$NOW\"}"; echo
  done
  ```

- **Como testar manualmente:**
  1. **Dashboard:** cartões com contadores (eventos, alertas, abertos, críticos…),
     blocos por severidade e por status, e os últimos alertas. Botão *Atualizar*.
  2. **Alertas:** lista com título, severidade, status, ativo, usuário, IP e data;
     filtros por *status* e *severity*, *Limpar filtros* e *Atualizar*.
  3. **Detalhe** (botão *Detalhe →*): dados completos + playbook recomendado com os
     passos. No seletor de status, mude para **Em análise** e salve; mude para
     **Resolvido** e confirme que aparece a *data de encerramento*; volte para
     **Aberto** e confirme que a data some.

- **Build do frontend** (typecheck + bundle), dentro do container:

  ```bash
  docker compose exec frontend npm run build
  ```

> Ainda **não** há ingestão visual de eventos no frontend (envio de eventos é feito
> pela API / pelo simulador de demonstração).

## Regras de detecção (API e tela)

A Tarefa 12 permite ajustar as 7 regras **sem deploy** (pós-MVP 0.1). O motor relê
os parâmetros a cada evento, então a mudança vale **a partir do próximo evento**.

- **Tela:** http://localhost:5173/rules — lista as regras (severidade, parâmetros,
  playbook, estado, última alteração); **Editar** abre o painel para mudar
  severidade, playbook, ligar/desligar (com confirmação), limiar/janela (só nas
  Regras 1 e 5) e descrição.
- **API** (detalhes em [`docs/API_SPEC.md`](docs/API_SPEC.md#detection-rules)):

  ```bash
  # Listar
  curl -s http://localhost:8080/api/rules

  # Ajustar a Regra 1 (o PUT substitui todos os campos editáveis)
  RULE_ID=<id da regra LoginFailed>
  curl -s -X PUT http://localhost:8080/api/rules/$RULE_ID \
    -H "Content-Type: application/json" \
    -d '{"description":"Mais de 3 falhas de login em 10 minutos.","severity":"High",
         "enabled":true,"threshold":3,"timeWindowMinutes":10,
         "recommendedPlaybookId":null}'
  ```

- **Como testar manualmente:**
  1. Em `/rules`, edite *Múltiplas falhas de login*: limiar **3**, salve e confira
     *mais de 3 em 10 min* e a data em **Alterada em**.
  2. Envie 4 `LoginFailed` para o mesmo usuário (laço da seção anterior com
     `seq 1 4`): o alerta surge na **4ª** falha.
  3. Tente limiar **0**: a tela mostra *Use um número inteiro entre 1 e 1000.* e não
     salva (a API responde 400).
  4. Desmarque **Regra ativa** de *Malware detectado*: aparece a confirmação e a
     linha fica *Desligada*. Religue ao final e volte o limiar da Regra 1 para **5**.

- `name` e `eventType` são somente leitura. Sem autenticação, a alteração é aberta a
  quem alcança a API — limitação aceita no MVP (ADR-008).

## Simulador de eventos de demonstração

A Tarefa 10B adiciona o script **`scripts/simulate-demo-events.sh`**, que envia
eventos para `POST /api/events` (com `X-Api-Key`) reproduzindo os cenários de
`docs/DEMO_SCENARIOS.md` para as 7 regras e **valida** o `alertsCreated` de cada um
(PASS/FAIL). Não altera backend nem banco além de ingerir eventos pela API pública.

**Pré-requisitos:** ambiente no ar (`docker compose up --build`) e as ferramentas
`bash`, `curl`, `jq` e GNU `date` (Linux). A **API key** é lida da variável de
ambiente `SOCLITE_INGESTION_API_KEY` (a mesma do backend) — e **nunca** é impressa,
gravada em arquivo ou colocada na URL.

```bash
# Da raiz do repositório, com o ambiente no ar:
SOCLITE_INGESTION_API_KEY=sua-chave ./scripts/simulate-demo-events.sh

# Opcional: outra URL, ativo fixo para a Regra 4, ou chave via arquivo.
SOCLITE_INGESTION_API_KEY=sua-chave ./scripts/simulate-demo-events.sh http://localhost:8080 --asset-id <uuid>
./scripts/simulate-demo-events.sh --api-key-file ./.apikey
```

**Saída:** por cenário (A–G), o `eventType`, o `alertsCreated` esperado/obtido e um
**PASS/FAIL**; ao final, o resumo do dashboard, a contagem PASS/FAIL/SKIP e os links
do frontend. Código de saída `0` se tudo passar, `1` se algum cenário falhar.

Cada execução usa um `RUN_ID` único (sufixo em `username` e no `service` do
`rawData`), gerando `dedupKey`s distintos por rodada — assim o script pode ser
rodado várias vezes durante a demo **sem** falso `FAIL` por supressão de duplicados
(ADR-007). Detalhes em [`scripts/README.md`](scripts/README.md).

**Onde ver os resultados:** <http://localhost:5173/dashboard> e
<http://localhost:5173/alerts> (ou via `GET /api/alerts` e
`GET /api/dashboard/summary`).

## Demonstração (roteiro e checklist)

Para apresentar o SOC Lite ao vivo, siga o guia completo em
[`docs/DEMO_ROTEIRO.md`](docs/DEMO_ROTEIRO.md): checklist pré-demo, comandos
reproduzíveis (subir ambiente, healthcheck, simulador), roteiro de 5–8 minutos
(problema → solução → demo ao vivo → arquitetura → fechamento) e troubleshooting.
Os cenários detalhados por regra estão em
[`docs/DEMO_SCENARIOS.md`](docs/DEMO_SCENARIOS.md).

## Estado atual

- **Tarefa 1 — concluída**: scaffold do backend (ASP.NET Core 8), frontend
  (Vue 3 + TypeScript), `docker-compose.yml` e healthcheck (`GET /api/health`).
- **Tarefa 2 — concluída**: entidades de domínio (`Asset`, `SecurityEvent`,
  `DetectionRule`, `Alert`, `Playbook` + enums), `AppDbContext`, EF Core sobre
  PostgreSQL e a migration inicial `InitialCreate`.
- **Tarefa 3 — concluída**: seed inicial idempotente (5 ativos de exemplo,
  6 playbooks e 7 regras de detecção) executado no startup, após as migrations.
  As regras guardam apenas metadados/parâmetros (ADR-002); a lógica de avaliação
  ainda não existe.
- **Tarefa 4 — concluída**: CRUD de Assets (`GET/POST/PUT/DELETE /api/assets`)
  com validação (FluentValidation), enums fechados, unicidade de nome (409) e
  tratamento de erros (400/404).
- **Tarefa 5 — concluída**: tela de Assets no frontend (`/assets`) com listagem,
  criação, edição e remoção (com confirmação), validação básica no cliente e
  tratamento das mensagens de erro da API (400/409). Apenas frontend — sem
  alterações de backend, migrations ou seed.
- **Tarefa 6 — concluída**: ingestão e listagem de eventos
  (`POST/GET /api/events`, `GET /api/events/{id}`) com `POST` protegido por
  `X-Api-Key` (ADR-004), validação (FluentValidation), `rawData` em `jsonb` e
  ordenação por mais recentes com limite (padrão 50, máx. 200).
- **Tarefa 7 — concluída**: motor de regras inicial (`Detection/`: `IDetectionRule`,
  `RuleEngine`, `MultipleFailedLoginsRule`) avaliado de forma síncrona no
  `POST /api/events` (ADR-002/003). Regra 1 (múltiplas falhas de login) cria alerta
  `High` na 6ª falha, com supressão de duplicados por `dedupKey` (ADR-007).
  `alertsCreated` passa a refletir os alertas criados. Inclui testes unitários
  (xUnit + EF Core InMemory). Sem alterações de migrations, seed ou modelo de dados.
- **Tarefa 8 — concluída**: APIs de alertas (`GET /api/alerts`,
  `GET /api/alerts/{id}`, `PATCH /api/alerts/{id}/status`), playbooks
  (`GET /api/playbooks`, `GET /api/playbooks/{id}`) e resumo de dashboard
  (`GET /api/dashboard/summary`), com filtros (status/severity/limit), ciclo de
  status com `closedAt` e testes de serviço. Apenas backend — sem alterações de
  migrations, seed ou modelo de dados.
- **Tarefa 9 — concluída**: frontend de dashboard e alertas (`/dashboard`,
  `/alerts`, `/alerts/:id`) consumindo as APIs da Tarefa 8 — cartões de resumo,
  lista com filtros (status/severity), detalhe com playbook recomendado e troca de
  status (com `closedAt`). Apenas frontend — sem alterações de backend, migrations,
  seed ou docker-compose.
- **Tarefa 9.1 — concluída**: polimento visual profissional do frontend — design
  system sóbrio de console SOC/SIEM (tokens de cor/espaçamento em
  `src/assets/main.css`, barra superior de navegação, botões/painéis/badges/tabelas
  padronizados, severidade e status codificados por cor). Apenas CSS/layout — sem
  alterações de comportamento, regras, backend, APIs, migrations ou banco.
- **Tarefa 10A — concluída**: regras de detecção 2–7 implementadas em
  `backend/SocLite.Api/Detection/` (uma classe por `eventType`), registradas no DI.
  Regra 2 usa fuso configurável (`SOCLITE_BUSINESS_TIMEZONE`, ADR-006); Regra 4 só
  dispara em ativo High/Critical. Supressão por `dedupKey` centralizada no
  `RuleEngine` (ADR-007). Testes xUnit (44/44). Sem alterações de migrations, seed
  ou modelo de dados.
- **Tarefa 10B — concluída**: simulador de eventos de demonstração
  (`scripts/simulate-demo-events.sh`) que reproduz e valida os cenários das 7 regras
  (PASS/FAIL), com `RUN_ID` único por execução (idempotente) e sem expor a API key.
  Apenas script + documentação — sem alterações de backend, frontend, migrations,
  seed ou modelo de dados.
- **Tarefa 10C — concluída**: roteiro/checklist da demo final em
  `docs/DEMO_ROTEIRO.md` (objetivo, checklist, comandos reproduzíveis, roteiro de
  5–8 min e troubleshooting) e correção documental do formato de `dedupKey` em
  `docs/API_SPEC.md`. Apenas documentação — sem alterações de código, script,
  migrations, seed ou modelo de dados. **Marco 5 concluído.**

- **Tarefa 11 — concluída**: manual do SOC Lite (`docs/MANUAL_SOC_LITE.md`) e guias
  de instalação, usuário, operação, segurança e roadmap. Apenas documentação.
- **Tarefa 12A — concluída (pós-MVP)**: API de gestão de regras
  (`GET /api/rules`, `GET/PUT /api/rules/{id}`) com validação, coluna `UpdatedAt`
  (migration `AddDetectionRuleUpdatedAt`) e ADR-008. Testes xUnit (59/59).
- **Tarefa 12B — concluída (pós-MVP)**: tela **Regras** (`/rules`) no frontend para
  ligar/desligar, ajustar severidade, limiar/janela, playbook e descrição; link na
  barra superior e na Home; barra de navegação rolável no celular.

O MVP 0.1 está demonstrável de ponta a ponta (ver `docs/DEMO_ROTEIRO.md`).
O plano completo está em `docs/IMPLEMENTATION_PLAN.md`.

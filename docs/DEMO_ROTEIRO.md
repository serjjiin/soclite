# Roteiro de Demonstração — SOC Lite

Guia completo e **reproduzível** para apresentar o SOC Lite ao vivo (pitch + demo
técnica) em 5–8 minutos. Complementa os cenários detalhados de
[`DEMO_SCENARIOS.md`](DEMO_SCENARIOS.md) e o simulador de
[`../scripts/README.md`](../scripts/README.md).

> **Objetivo da demo:** mostrar, de ponta a ponta, como o SOC Lite detecta eventos
> suspeitos, gera alertas priorizados por severidade, deduplica ruído e orienta a
> resposta por playbooks — tudo numa ferramenta própria, simples e auto-hospedável.

---

## 1. Checklist pré-demo

Marque tudo **antes** de apresentar (idealmente com o ambiente já no ar):

- [ ] **Docker** e **Docker Compose** instalados e o daemon rodando.
- [ ] Arquivo **`.env`** existe na raiz (se não: `cp .env.example .env` e ajuste).
- [ ] **API key de ingestão** definida em `.env` (`SOCLITE_INGESTION_API_KEY`).
- [ ] Portas **8080** (API) e **5173** (frontend) livres.
- [ ] **`jq`** e **`curl`** instalados (necessários para o simulador).
- [ ] Script executável: `chmod +x scripts/simulate-demo-events.sh` (já vem `+x`).
- [ ] Ambiente de pé e saudável (passo 2) — fazer o **primeiro build antes** da
      apresentação, pois ele baixa imagens e pode demorar.
- [ ] Navegador aberto em **`/dashboard`** e **`/alerts`** (abas separadas).

Verificação rápida das ferramentas:

```bash
docker --version && docker compose version && jq --version && curl --version | head -1
```

---

## 2. Subir e verificar o ambiente

```bash
# Da raiz do repositório:
docker compose up --build
# Backend:   http://localhost:8080
# Frontend:  http://localhost:5173
# Postgres:  localhost:5432
```

Verifique a saúde da API (em outro terminal):

```bash
curl http://localhost:8080/api/health
# esperado: status "ok", databaseConfigured:true, ingestionApiKeyConfigured:true
```

> Se `ingestionApiKeyConfigured` for `false`, a chave não está no `.env`. Ajuste e
> rode `docker compose up -d` novamente.

---

## 3. Gerar os eventos de demonstração (simulador)

Carregue a API key a partir do `.env` (sem digitá-la/expô-la) e rode o simulador:

```bash
export SOCLITE_INGESTION_API_KEY="$(grep '^SOCLITE_INGESTION_API_KEY=' .env | cut -d= -f2-)"
./scripts/simulate-demo-events.sh
```

O script dispara um cenário por regra (1–7), imprime **PASS/FAIL** com o
`alertsCreated` esperado/obtido, mostra o resumo do dashboard e os links do
frontend. Resultado esperado: **7/7 PASS**. Pode rodar várias vezes (usa um
`RUN_ID` único por execução; não gera falso FAIL por deduplicação).

---

## 4. Roteiro de apresentação (5–8 min)

### A) Problema (~1 min)

> "Pequenas e médias empresas recebem eventos de segurança — falhas de login,
> acessos negados, malware — mas raramente têm um SOC. Sem detecção e priorização,
> incidentes passam despercebidos até virarem crise."

### B) Solução (~1 min)

> "O **SOC Lite** é um mini-SIEM próprio: cadastra **ativos**, recebe **eventos** por
> API, aplica **regras de detecção**, gera **alertas** priorizados por severidade,
> deduplica ruído e recomenda **playbooks** de resposta — com um **dashboard** para
> visão geral. Tudo self-hosted, sem depender de Splunk/Wazuh/Elastic."

### C) Demonstração ao vivo (~3–4 min)

Siga esta ordem (tudo já está no ar e os eventos do passo 3 já foram gerados):

1. **Home** — `http://localhost:5173` — visão geral e navegação.
2. **Ativos** — `http://localhost:5173/assets` — mostre os 5 ativos do seed
   (note `SRV-DB-01` como `Critical`); "é o inventário que dá contexto aos alertas".
3. **Rodar o simulador** (se ainda não rodou, ou rode de novo ao vivo) — mostre o
   terminal com os **PASS** por regra: "cada cenário virou alerta".
4. **Dashboard** — `http://localhost:5173/dashboard` — contadores (abertos,
   críticos, altos), distribuição por severidade/status e últimos alertas.
5. **Alertas** — `http://localhost:5173/alerts` — lista filtrável por status e
   severidade; aponte os diferentes tipos (malware `Critical`, falhas de login
   `High`, acesso negado `Medium`).
6. **Detalhe do alerta** — clique em *Detalhe →* num alerta `High`/`Critical` —
   mostre ativo afetado, usuário, IP, regra que disparou e a `dedupKey`.
7. **Playbook recomendado** — no detalhe, mostre os passos de resposta (ex.: malware
   → isolar, preservar evidências, verificar backups).
8. **Trocar status** — mude `Open → InAnalysis → Resolved`; mostre o
   `closedAt` sendo preenchido e o dashboard refletindo a mudança.

### D) Arquitetura (~1 min)

> "Por baixo: **ASP.NET Core 8** (Web API), **PostgreSQL** com **EF Core**, frontend
> **Vue 3 + TypeScript**, tudo orquestrado por **Docker Compose**. A ingestão de
> eventos é protegida por **API key** (`X-Api-Key`). O **RuleEngine** avalia cada
> evento de forma síncrona: uma classe por tipo de evento, parâmetros configuráveis
> no banco (motor híbrido), e supressão de duplicados por `dedupKey`."

Pontos de arquitetura (ver ADRs em `docs/adr/`):

- Motor de regras híbrido — parâmetros no banco, lógica em código (ADR-002).
- Avaliação síncrona no request, com `alertsCreated` na resposta (ADR-003).
- API key na ingestão (ADR-004); timezone de negócio configurável (ADR-006).
- Supressão de alertas duplicados por `dedupKey` (ADR-007).

### E) Fechamento — valor (~1 min)

> "O SOC Lite entrega o essencial de um SOC para quem não tem um: **detecção**
> automática, **priorização** por severidade, **resposta orientada** por playbooks e
> **rastreabilidade** (cada alerta tem origem, contexto e ciclo de status). É simples,
> próprio e extensível — uma base real, não um agregado de ferramentas."

---

## 5. Encerrar o ambiente

```bash
docker compose down          # para os serviços (mantém os dados no volume)
docker compose down -v       # OPCIONAL: também apaga o volume do Postgres (zera dados)
```

> Use `down -v` apenas se quiser uma demo "limpa" na próxima vez. Ele **apaga todos
> os eventos e alertas**; o seed (ativos, playbooks, regras) é recriado no próximo
> `up`.

---

## 6. Troubleshooting

| Sintoma | Causa provável | Ação |
|---------|----------------|------|
| `curl .../api/health` não responde | Backend ainda subindo ou porta ocupada | Aguarde alguns segundos; cheque `docker compose ps` e a porta 8080. |
| `ingestionApiKeyConfigured:false` | `SOCLITE_INGESTION_API_KEY` ausente no `.env` | Defina a chave no `.env` e rode `docker compose up -d`. |
| Simulador: `ERRO: ... API key não está configurada` | Variável não exportada no shell | `export SOCLITE_INGESTION_API_KEY=...` (ver passo 3). |
| Simulador: `ferramenta obrigatória ausente: 'jq'` | `jq` não instalado | `sudo apt-get install jq` (ou equivalente). |
| Regra 4 aparece como **SKIP** | Sem ativo `High`/`Critical` | Use `--asset-id <uuid>` ou confirme que o seed carregou (`SRV-DB-01`). |
| Alerta esperado retornou `alertsCreated:0` ao enviar evento **manual** | `dedupKey` já ativo (alerta `Open`) ou `occurredAt` no futuro/horário comercial | Prefira o simulador (usa `RUN_ID` único e sábado UTC p/ Regra 2); ou resolva o alerta antes. |
| Portas 8080/5173 ocupadas | Outro serviço usando as portas | Libere as portas ou ajuste o mapeamento no `docker-compose.yml`. |
| Primeiro `up` muito lento | Download de imagens + build | Faça o build **antes** da apresentação. |

> **Observação de segurança:** a leitura das APIs (`GET`) é aberta no MVP (sem login —
> ADR-004); apenas a **ingestão** exige API key. Não exponha o ambiente de demo na
> internet pública.

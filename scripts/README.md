# scripts/ — utilitários do SOC Lite

## `simulate-demo-events.sh` — simulador de eventos de demonstração

Envia eventos para `POST /api/events` (autenticado por `X-Api-Key`) reproduzindo os
cenários de [`docs/DEMO_SCENARIOS.md`](../docs/DEMO_SCENARIOS.md) para as 7 regras de
detecção do MVP e **valida** o `alertsCreated` de cada cenário (PASS/FAIL). Não altera
o backend nem o banco além de ingerir eventos pela API pública.

### Pré-requisitos

- Ambiente do SOC Lite no ar: `docker compose up --build` (API em `http://localhost:8080`).
- Ferramentas de linha de comando: **`bash`**, **`curl`**, **`jq`** e **GNU `date`**
  (Linux). No Debian/Ubuntu: `sudo apt-get install curl jq`.

### Configuração

| Variável / argumento | Obrigatório | Default | Descrição |
|----------------------|-------------|---------|-----------|
| `SOCLITE_INGESTION_API_KEY` | **sim** | — | Chave da API de ingestão (header `X-Api-Key`), a mesma do backend. |
| `SOCLITE_API_URL` ou 1º argumento | não | `http://localhost:8080` | Base URL da API. |
| `SOCLITE_ASSET_ID` ou `--asset-id <uuid>` | não | autodetectado | Ativo usado na Regra 4 (serviço crítico parado). |
| `SOCLITE_DEMO_USER` | não | `demo` | Prefixo de username dos eventos de demo. |
| `--api-key-file <caminho>` | não | — | Lê a chave de um arquivo (alternativa segura à env). |

> **Segurança:** a API key **nunca** é impressa, gravada em arquivo nem colocada na
> URL. Por isso o script aceita a chave apenas via variável de ambiente ou via
> `--api-key-file` (caminho de arquivo), **não** como argumento literal — evitando
> que ela vaze no histórico do shell ou na lista de processos (`ps`).

### Como rodar

```bash
# A partir da raiz do repositório, com o ambiente no ar:
SOCLITE_INGESTION_API_KEY=sua-chave ./scripts/simulate-demo-events.sh

# Apontando para outra URL e fixando o ativo da Regra 4:
SOCLITE_INGESTION_API_KEY=sua-chave \
  ./scripts/simulate-demo-events.sh http://localhost:8080 --asset-id <uuid>

# Lendo a chave de um arquivo (não expõe a chave em ps/histórico):
./scripts/simulate-demo-events.sh --api-key-file ./.apikey
```

### O que esperar na saída

Para cada cenário (A–G) o script imprime o `eventType`, o `alertsCreated` esperado
e o obtido, e um **PASS/FAIL**. Ao final, mostra o resumo do dashboard
(`GET /api/dashboard/summary`), a contagem PASS/FAIL/SKIP e os links do frontend
(`/dashboard` e `/alerts`). O código de saída é **0** se nenhum cenário falhar e
**1** caso contrário (útil em CI/scripts).

A Regra 4 fica como **SKIP** apenas se não houver ativo `High`/`Critical` (o seed
inclui `SRV-DB-01` como `Critical`, então normalmente roda).

### Pode rodar várias vezes (idempotência)

Cada execução usa um `RUN_ID` único (timestamp) como sufixo de `username` e do
`service` em `rawData`. Isso gera `dedupKey`s distintos a cada rodada, evitando que a
supressão de duplicados do motor de regras (ADR-007) produza um falso `FAIL` quando o
script é executado repetidamente — importante durante uma demo ao vivo.

### Onde ver os resultados

- Dashboard: <http://localhost:5173/dashboard>
- Alertas: <http://localhost:5173/alerts>
- Ou pela API: `GET /api/alerts` e `GET /api/dashboard/summary`.

### Demonstração guiada

Para o roteiro de apresentação completo (checklist, comandos, passo a passo de 5–8
minutos e troubleshooting), veja [`../docs/DEMO_ROTEIRO.md`](../docs/DEMO_ROTEIRO.md).

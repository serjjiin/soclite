# Guia de Instalação e Execução — SOC Lite

Como subir o SOC Lite localmente com Docker Compose. Faz parte da documentação
principal — ver o [Manual do SOC Lite](MANUAL_SOC_LITE.md).

## 1. Pré-requisitos

- **Docker** e **Docker Compose** instalados, com o daemon em execução.
- Portas **8080** (API), **5173** (frontend) e **5432** (PostgreSQL) livres.
- Para o simulador e testes via linha de comando: **`curl`**, **`jq`** e GNU
  **`date`** (Linux). No Debian/Ubuntu: `sudo apt-get install curl jq`.

Verificação rápida:

```bash
docker --version && docker compose version
```

## 2. Configuração (`.env`)

O Docker Compose lê as variáveis do arquivo `.env` na raiz do repositório. Copie o
exemplo e ajuste os valores **locais** (nunca versione o `.env` — ele está no
`.gitignore`):

```bash
cp .env.example .env
```

Variáveis principais (ver `.env.example` para a lista completa):

| Variável | Descrição |
|----------|-----------|
| `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` | Credenciais do PostgreSQL local. |
| `ConnectionStrings__DefaultConnection` | String de conexão do EF Core (host `postgres` dentro do Docker). |
| `SOCLITE_INGESTION_API_KEY` | **Chave da API de ingestão** (header `X-Api-Key`). Defina um valor próprio. |
| `SOCLITE_BUSINESS_TIMEZONE` | Fuso de negócio das regras sensíveis a horário (ADR-006). Padrão `America/Sao_Paulo`. |
| `SOCLITE_CORS_ORIGINS` | Origens permitidas para CORS (separadas por vírgula). |
| `VITE_API_PROXY_TARGET` | Alvo do proxy `/api` do frontend (no Docker, `http://backend:8080`). |

> **Segurança:** não comite o `.env` nem segredos. Use credenciais de
> desenvolvimento no ambiente local (ver [Segurança e limitações](SEGURANCA_E_LIMITACOES.md)).

## 3. Subir o ambiente

```bash
docker compose up --build
```

Sobe três serviços (PostgreSQL + backend + frontend). O backend só inicia **após**
o PostgreSQL ficar saudável (healthcheck do Compose), aplica as migrations
automaticamente e roda o seed idempotente (5 ativos, 6 playbooks, 7 regras).

Serviços expostos:

| Serviço | URL/porta |
|---------|-----------|
| Backend (API) | <http://localhost:8080> |
| Frontend (Vue) | <http://localhost:5173> |
| PostgreSQL | `localhost:5432` |

> O primeiro `up --build` baixa imagens e compila — pode demorar. Em uma demo, faça
> o build **antes** da apresentação.

## 4. Healthcheck

Confirme que a API está saudável:

```bash
curl http://localhost:8080/api/health
```

Resposta esperada (exemplo):

```json
{
  "status": "ok",
  "service": "SocLite.Api",
  "timeUtc": "2026-06-19T12:00:00Z",
  "businessTimezone": "America/Sao_Paulo",
  "databaseConfigured": true,
  "ingestionApiKeyConfigured": true
}
```

Pelo frontend: abra <http://localhost:5173>; a Home chama `GET /api/health` e mostra
**API online** com os indicadores de configuração.

> Se `ingestionApiKeyConfigured` for `false`, a chave não está no `.env`. Ajuste
> `SOCLITE_INGESTION_API_KEY` e rode `docker compose up -d` de novo.

## 5. Validar o banco e o seed (opcional)

As migrations rodam no startup (`db.Database.Migrate()`). Para conferir o schema e o
seed (contagens esperadas: **5 ativos / 6 playbooks / 7 regras**):

```bash
# Tabelas do banco (use as credenciais do seu .env).
docker exec -it soclite-postgres psql -U soclite -d soclite -c "\dt"

# Contagens do seed.
docker exec -it soclite-postgres psql -U soclite -d soclite -c '
  SELECT (SELECT COUNT(*) FROM "Assets")         AS assets,
         (SELECT COUNT(*) FROM "Playbooks")      AS playbooks,
         (SELECT COUNT(*) FROM "DetectionRules") AS rules;'
```

Tabelas esperadas: `Assets`, `SecurityEvents`, `DetectionRules`, `Alerts`,
`Playbooks` e o controle de migrations `__EFMigrationsHistory`. O seed é
**idempotente**: reiniciar o backend (`docker compose restart backend`) não duplica
os dados.

## 6. Build do frontend (opcional)

Typecheck + bundle de produção, dentro do container:

```bash
docker compose exec frontend npm run build
```

## 7. Parar o ambiente

```bash
docker compose down       # para os serviços (mantém os dados no volume)
docker compose down -v    # OPCIONAL: também apaga o volume do Postgres (zera eventos/alertas)
```

> `down -v` apaga **todos os eventos e alertas**; o seed (ativos, playbooks, regras)
> é recriado no próximo `up`. Use apenas se quiser um ambiente "limpo".

## Próximos passos

- Gerar dados de demonstração: ver [Roteiro de demo](DEMO_ROTEIRO.md) e o simulador
  em [`scripts/README.md`](../scripts/README.md).
- Usar as telas: [Guia do usuário](GUIA_USUARIO.md).
- Enviar eventos pela API: [Guia de API](API_SPEC.md).

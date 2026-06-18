#!/usr/bin/env bash
#
# SOC Lite — Simulador de eventos de demonstração (Tarefa 10B).
#
# Envia eventos para POST /api/events (autenticado por X-Api-Key) reproduzindo os
# cenários de docs/DEMO_SCENARIOS.md para as 7 regras de detecção do MVP, e valida
# o alertsCreated de cada cenário (PASS/FAIL). Não altera backend nem banco além de
# ingerir eventos pela API pública.
#
# Uso:
#   SOCLITE_INGESTION_API_KEY=sua-chave ./scripts/simulate-demo-events.sh
#   SOCLITE_INGESTION_API_KEY=... ./scripts/simulate-demo-events.sh http://localhost:8080
#   SOCLITE_INGESTION_API_KEY=... ./scripts/simulate-demo-events.sh --asset-id <uuid>
#
# Configuração (todas opcionais, exceto a API key):
#   SOCLITE_INGESTION_API_KEY   (obrigatória) chave da API de ingestão (X-Api-Key).
#   SOCLITE_API_URL             base URL da API (default http://localhost:8080);
#                               também aceita como 1º argumento posicional.
#   SOCLITE_ASSET_ID            assetId a usar na Regra 4; também via --asset-id.
#   SOCLITE_DEMO_USER           prefixo de username para a demo (default "demo").
#
# Alternativa segura à variável de ambiente para a chave:
#   --api-key-file <caminho>    lê a chave de um arquivo (não expõe em ps/histórico).
#
# A API key NUNCA é impressa, registrada em arquivo, nem colocada na URL.
#
# Pré-requisitos: bash, curl, jq e GNU date (Linux). Requer a API do SOC Lite no ar
# (docker compose up --build).

set -euo pipefail

# ----------------------------------------------------------------------------
# Configuração e parsing de argumentos
# ----------------------------------------------------------------------------
API_URL="${SOCLITE_API_URL:-http://localhost:8080}"
ASSET_ID="${SOCLITE_ASSET_ID:-}"
DEMO_USER="${SOCLITE_DEMO_USER:-demo}"
API_KEY="${SOCLITE_INGESTION_API_KEY:-}"
API_KEY_FILE=""

usage() {
    sed -n '3,33p' "$0" | sed 's/^# \{0,1\}//'
    exit "${1:-0}"
}

while [[ $# -gt 0 ]]; do
    case "$1" in
        -h|--help) usage 0 ;;
        --asset-id) ASSET_ID="${2:-}"; shift 2 ;;
        --api-key-file) API_KEY_FILE="${2:-}"; shift 2 ;;
        http://*|https://*) API_URL="$1"; shift ;;
        *) echo "Argumento desconhecido: $1" >&2; usage 1 ;;
    esac
done

# A chave pode vir de um arquivo (caminho seguro), tendo prioridade sobre a env.
if [[ -n "$API_KEY_FILE" ]]; then
    if [[ ! -r "$API_KEY_FILE" ]]; then
        echo "ERRO: arquivo de API key não encontrado/legível: $API_KEY_FILE" >&2
        exit 1
    fi
    # Lê a primeira linha não vazia, sem ecoar o conteúdo.
    API_KEY="$(grep -m1 -v '^[[:space:]]*$' "$API_KEY_FILE" | tr -d '\r\n' || true)"
fi

API_URL="${API_URL%/}"  # remove barra final

# ----------------------------------------------------------------------------
# Cores (apenas se a saída for um terminal)
# ----------------------------------------------------------------------------
if [[ -t 1 ]]; then
    C_RESET=$'\e[0m'; C_BOLD=$'\e[1m'; C_GREEN=$'\e[32m'; C_RED=$'\e[31m'
    C_YELLOW=$'\e[33m'; C_CYAN=$'\e[36m'; C_DIM=$'\e[2m'
else
    C_RESET=""; C_BOLD=""; C_GREEN=""; C_RED=""; C_YELLOW=""; C_CYAN=""; C_DIM=""
fi

info()  { echo "${C_CYAN}$*${C_RESET}"; }
warn()  { echo "${C_YELLOW}$*${C_RESET}" >&2; }
err()   { echo "${C_RED}$*${C_RESET}" >&2; }

PASS_COUNT=0
FAIL_COUNT=0
SKIP_COUNT=0

# ----------------------------------------------------------------------------
# Preflight
# ----------------------------------------------------------------------------
for tool in curl jq date; do
    if ! command -v "$tool" >/dev/null 2>&1; then
        err "ERRO: ferramenta obrigatória ausente: '$tool'."
        err "Instale-a e tente novamente (no Debian/Ubuntu: sudo apt-get install $tool)."
        exit 1
    fi
done

if [[ -z "$API_KEY" ]]; then
    err "ERRO: a API key não está configurada."
    err "Defina a variável de ambiente SOCLITE_INGESTION_API_KEY (mesma do backend),"
    err "por exemplo:  SOCLITE_INGESTION_API_KEY=sua-chave $0"
    err "ou use:       $0 --api-key-file /caminho/seguro/para/chave"
    exit 1
fi

# Confere se a API está no ar (sem precisar da chave).
if ! curl -fsS "$API_URL/api/health" >/dev/null 2>&1; then
    err "ERRO: não foi possível acessar $API_URL/api/health."
    err "A API está no ar? Suba o ambiente com:  docker compose up --build"
    exit 1
fi

# Identificadores únicos por execução: evitam colisão de dedupKey ao rodar o script
# várias vezes (a supressão de duplicados do RuleEngine só age sobre alertas ativos).
RUN_ID="$(date -u +%Y%m%d-%H%M%S)-$$"

# occurredAt "agora" (UTC, ISO 8601) para os eventos não sensíveis a horário.
now_utc() { date -u +%Y-%m-%dT%H:%M:%SZ; }

# occurredAt para a Regra 2: último sábado às 12:00 UTC. Sábado é fim de semana em
# qualquer fuso e está sempre no passado, então a regra dispara independentemente do
# SOCLITE_BUSINESS_TIMEZONE, sem esbarrar na validação de "futuro".
weekend_utc() { date -u -d "last saturday 12:00" +%Y-%m-%dT%H:%M:%SZ; }

info "${C_BOLD}SOC Lite — Simulador de eventos de demonstração${C_RESET}"
info "API:     $API_URL"
info "Run ID:  $RUN_ID"
echo

# ----------------------------------------------------------------------------
# Envio de um evento. Imprime nada sensível; devolve o alertsCreated via stdout.
# Em erro HTTP, escreve no stderr (sem a API key) e devolve string vazia.
# ----------------------------------------------------------------------------
post_event() {
    local payload="$1"
    local resp body code
    # -w anexa o status HTTP na última linha; a key vai só no header, nunca impressa.
    resp="$(curl -sS -w $'\n%{http_code}' -X POST "$API_URL/api/events" \
        -H 'Content-Type: application/json' \
        -H "X-Api-Key: $API_KEY" \
        -d "$payload" 2>/dev/null)" || { err "  falha de rede ao enviar evento"; return 0; }

    code="$(printf '%s' "$resp" | tail -n1)"
    body="$(printf '%s' "$resp" | sed '$d')"

    if [[ "$code" != "201" ]]; then
        err "  HTTP $code ao enviar evento: $(printf '%s' "$body" | jq -rc '.errors // .title // .' 2>/dev/null || printf '%s' "$body")"
        return 0
    fi
    printf '%s' "$body" | jq -r '.alertsCreated'
}

# Monta o JSON do evento de forma segura (jq escapa os valores).
build_payload() {
    # args: eventType severity message username sourceIp occurredAt assetId rawDataJson
    jq -nc \
        --arg et "$1" --arg sev "$2" --arg msg "$3" \
        --arg user "$4" --arg ip "$5" --arg ts "$6" \
        --arg asset "$7" --argjson raw "${8:-null}" \
        '{
            eventType: $et,
            severity: $sev,
            message: $msg,
            occurredAt: $ts
        }
        + (if $user != "" then {username: $user} else {} end)
        + (if $ip   != "" then {sourceIp: $ip}  else {} end)
        + (if $asset != "" then {assetId: $asset} else {} end)
        + (if $raw  != null then {rawData: $raw} else {} end)'
}

# Imprime o resultado de um cenário e atualiza os contadores.
report() {
    # args: nome eventType esperado obtido
    local name="$1" et="$2" expected="$3" got="$4"
    echo "  eventType: ${C_BOLD}$et${C_RESET}  | alertsCreated esperado: $expected | obtido: ${got:-<erro>}"
    if [[ "${got:-}" == "$expected" ]]; then
        echo "  ${C_GREEN}PASS${C_RESET} — $name"
        PASS_COUNT=$((PASS_COUNT + 1))
    else
        echo "  ${C_RED}FAIL${C_RESET} — $name"
        FAIL_COUNT=$((FAIL_COUNT + 1))
    fi
    echo
}

# ----------------------------------------------------------------------------
# Resolução do assetId para a Regra 4 (precisa de ativo High/Critical)
# ----------------------------------------------------------------------------
resolve_asset() {
    if [[ -n "$ASSET_ID" ]]; then
        info "Ativo para a Regra 4: $ASSET_ID (informado)"
        return 0
    fi
    local assets
    assets="$(curl -fsS "$API_URL/api/assets" 2>/dev/null || echo '[]')"
    # Prefere Critical; depois High.
    # `// "" ` cobre array vazio; `2>/dev/null || true` evita abortar (set -e) caso a
    # API retorne, no futuro, algo que não seja um array de ativos.
    ASSET_ID="$(printf '%s' "$assets" | jq -r '
        ([.[] | select(.criticality=="Critical")] + [.[] | select(.criticality=="High")])
        | (.[0].id // "")' 2>/dev/null || true)"
    local asset_name
    asset_name="$(printf '%s' "$assets" | jq -r --arg id "$ASSET_ID" '.[] | select(.id==$id) | .name' 2>/dev/null || true)"
    if [[ -n "$ASSET_ID" ]]; then
        info "Ativo para a Regra 4: $asset_name ($ASSET_ID) — criticidade High/Critical"
    else
        warn "Nenhum ativo High/Critical encontrado; a Regra 4 será pulada (SKIP)."
    fi
    echo
}

# ============================================================================
# Cenários
# ============================================================================

# A) Regra 1 — Múltiplas falhas de login (6 LoginFailed para o mesmo usuário).
scenario_failed_logins() {
    local user="${DEMO_USER}-r1-${RUN_ID}"
    info "${C_BOLD}[A] Regra 1 — Múltiplas falhas de login${C_RESET}"
    echo "  Enviando 6 LoginFailed para '$user' (dispara na 6ª)..."
    local got=""
    for n in $(seq 1 6); do
        local raw; raw="$(jq -nc --arg s "simulator" --argjson a "$n" '{origin:$s, attempt:$a}')"
        local payload; payload="$(build_payload "LoginFailed" "Medium" "Falha de login $n" "$user" "192.168.50.11" "$(now_utc)" "" "$raw")"
        got="$(post_event "$payload")"
        echo "    falha #$n -> alertsCreated=${got:-<erro>}"
    done
    report "Regra 1 (múltiplas falhas de login)" "LoginFailed" "1" "$got"
}

# B) Regra 2 — AdminLogin fora do horário comercial (fim de semana).
scenario_admin_after_hours() {
    local user="${DEMO_USER}-r2-${RUN_ID}"
    info "${C_BOLD}[B] Regra 2 — Login administrativo fora do horário comercial${C_RESET}"
    local raw; raw="$(jq -nc '{origin:"simulator", note:"weekend login"}')"
    local payload; payload="$(build_payload "AdminLogin" "High" "Login administrativo fora do horário" "$user" "192.168.50.12" "$(weekend_utc)" "" "$raw")"
    local got; got="$(post_event "$payload")"
    report "Regra 2 (admin login fora do horário)" "AdminLogin" "1" "$got"
}

# C) Regra 3 — Criação de usuário privilegiado.
scenario_privileged_user() {
    local user="${DEMO_USER}-r3-${RUN_ID}"
    info "${C_BOLD}[C] Regra 3 — Criação de usuário privilegiado${C_RESET}"
    local raw; raw="$(jq -nc --arg u "$user" '{origin:"simulator", createdUser:$u}')"
    local payload; payload="$(build_payload "AdminUserCreated" "Critical" "Novo usuário privilegiado criado" "$user" "192.168.50.13" "$(now_utc)" "" "$raw")"
    local got; got="$(post_event "$payload")"
    report "Regra 3 (usuário privilegiado criado)" "AdminUserCreated" "1" "$got"
}

# D) Regra 4 — Serviço crítico parado (ativo High/Critical). Service único por run.
scenario_service_stopped() {
    info "${C_BOLD}[D] Regra 4 — Serviço crítico parado${C_RESET}"
    if [[ -z "$ASSET_ID" ]]; then
        echo "  ${C_YELLOW}SKIP${C_RESET} — nenhum ativo High/Critical disponível."
        echo
        SKIP_COUNT=$((SKIP_COUNT + 1))
        return 0
    fi
    # Service único por execução: a dedupKey da Regra 4 inclui o serviço, então
    # execuções repetidas não são suprimidas como duplicadas.
    local raw; raw="$(jq -nc --arg s "svc-${RUN_ID}" '{origin:"simulator", service:$s}')"
    local payload; payload="$(build_payload "ServiceStopped" "High" "Serviço crítico parado" "" "" "$(now_utc)" "$ASSET_ID" "$raw")"
    local got; got="$(post_event "$payload")"
    report "Regra 4 (serviço crítico parado)" "ServiceStopped" "1" "$got"
}

# E) Regra 5 — Acesso negado repetido (11 AccessDenied; dispara na 11ª).
scenario_access_denied() {
    local user="${DEMO_USER}-r5-${RUN_ID}"
    info "${C_BOLD}[E] Regra 5 — Acesso negado repetido${C_RESET}"
    echo "  Enviando 11 AccessDenied para '$user' (dispara na 11ª)..."
    local got=""
    for n in $(seq 1 11); do
        local raw; raw="$(jq -nc --argjson a "$n" '{origin:"simulator", attempt:$a}')"
        local payload; payload="$(build_payload "AccessDenied" "Medium" "Acesso negado $n" "$user" "192.168.50.15" "$(now_utc)" "" "$raw")"
        got="$(post_event "$payload")"
        echo "    negação #$n -> alertsCreated=${got:-<erro>}"
    done
    report "Regra 5 (acessos negados repetidos)" "AccessDenied" "1" "$got"
}

# F) Regra 6 — Malware detectado.
scenario_malware() {
    info "${C_BOLD}[F] Regra 6 — Malware detectado${C_RESET}"
    local asset_arg="${ASSET_ID:-}"
    local raw; raw="$(jq -nc --arg r "$RUN_ID" '{origin:"simulator", signature:("EICAR-test-"+$r)}')"
    local payload; payload="$(build_payload "MalwareDetected" "Critical" "Possível malware detectado" "" "192.168.50.16" "$(now_utc)" "$asset_arg" "$raw")"
    local got; got="$(post_event "$payload")"
    report "Regra 6 (malware detectado)" "MalwareDetected" "1" "$got"
}

# G) Regra 7 — Transferência incomum de grande volume de dados.
scenario_large_transfer() {
    local user="${DEMO_USER}-r7-${RUN_ID}"
    info "${C_BOLD}[G] Regra 7 — Transferência incomum de dados${C_RESET}"
    local raw; raw="$(jq -nc '{origin:"simulator", destination:"203.0.113.9", bytes:5368709120}')"
    local payload; payload="$(build_payload "LargeDataTransfer" "High" "Transferência incomum de grande volume de dados" "$user" "192.168.50.17" "$(now_utc)" "" "$raw")"
    local got; got="$(post_event "$payload")"
    report "Regra 7 (transferência de dados)" "LargeDataTransfer" "1" "$got"
}

# ----------------------------------------------------------------------------
# Resumo do dashboard (leitura aberta no MVP)
# ----------------------------------------------------------------------------
print_dashboard_summary() {
    local summary
    summary="$(curl -fsS "$API_URL/api/dashboard/summary" 2>/dev/null || echo '{}')"
    info "${C_BOLD}Resumo do dashboard (GET /api/dashboard/summary)${C_RESET}"
    printf '%s' "$summary" | jq -r '
        "  totalAlerts:    \(.totalAlerts // 0)",
        "  openAlerts:     \(.openAlerts // 0)",
        "  criticalAlerts: \(.criticalAlerts // 0)",
        "  highAlerts:     \(.highAlerts // 0)",
        "  latestAlerts:   \((.latestAlerts // []) | length)"' 2>/dev/null || echo "  (resumo indisponível)"
    echo
}

# ============================================================================
# Execução
# ============================================================================
resolve_asset

scenario_failed_logins
scenario_admin_after_hours
scenario_privileged_user
scenario_service_stopped
scenario_access_denied
scenario_malware
scenario_large_transfer

print_dashboard_summary

TOTAL=$((PASS_COUNT + FAIL_COUNT + SKIP_COUNT))
info "${C_BOLD}Resumo da execução${C_RESET}"
echo "  Cenários executados: $TOTAL"
echo "  ${C_GREEN}PASS: $PASS_COUNT${C_RESET}  ${C_RED}FAIL: $FAIL_COUNT${C_RESET}  ${C_YELLOW}SKIP: $SKIP_COUNT${C_RESET}"
echo
info "Veja os resultados no frontend:"
echo "  Dashboard: ${C_DIM}http://localhost:5173/dashboard${C_RESET}"
echo "  Alertas:   ${C_DIM}http://localhost:5173/alerts${C_RESET}"
echo

if [[ "$FAIL_COUNT" -gt 0 ]]; then
    exit 1
fi
exit 0

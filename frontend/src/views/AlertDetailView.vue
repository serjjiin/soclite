<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import {
  ALERT_STATUSES,
  STATUS_LABELS,
  type AlertStatus,
  extractApiError
} from '../api/alerts'
import { getPlaybook, type Playbook } from '../api/playbooks'
import { useAlertsStore } from '../stores/alerts'
import { formatDate } from '../utils/format'

const route = useRoute()
const store = useAlertsStore()

const id = route.params.id as string
const selectedStatus = ref<AlertStatus>('Open')
const playbook = ref<Playbook | null>(null)
const playbookError = ref<string | null>(null)
const saving = ref(false)
const successMessage = ref<string | null>(null)
const saveError = ref<string | null>(null)

async function loadPlaybookSteps(playbookId: string | null) {
  playbook.value = null
  playbookError.value = null
  if (!playbookId) return
  try {
    playbook.value = await getPlaybook(playbookId)
  } catch (e) {
    // O detalhe não deve quebrar se o playbook falhar — mostramos só um aviso.
    playbookError.value = extractApiError(e)
  }
}

// Sincroniza o seletor e os steps quando o alerta carrega/atualiza.
watch(
  () => store.selected,
  (alert) => {
    if (alert) {
      selectedStatus.value = alert.status
      loadPlaybookSteps(alert.recommendedPlaybookId)
    }
  }
)

async function saveStatus() {
  if (!store.selected) return
  saving.value = true
  successMessage.value = null
  saveError.value = null
  try {
    await store.changeStatus(store.selected.id, selectedStatus.value)
    successMessage.value = 'Status atualizado com sucesso.'
  } catch (e) {
    saveError.value = extractApiError(e)
  } finally {
    saving.value = false
  }
}

onMounted(() => {
  store.loadAlert(id)
})
</script>

<template>
  <div class="page page--narrow">
    <div class="crumb">
      <RouterLink to="/alerts">← Alertas</RouterLink>
    </div>

    <p v-if="store.loading" class="muted">Carregando alerta…</p>
    <p v-else-if="store.error" class="note note--error">Erro: {{ store.error }}</p>

    <template v-else-if="store.selected">
      <div class="page-head">
        <div>
          <h1>{{ store.selected.title }}</h1>
          <div class="badges">
            <span class="badge" :class="`badge--sev-${store.selected.severity.toLowerCase()}`">{{ store.selected.severity }}</span>
            <span class="badge" :class="`badge--st-${store.selected.status.toLowerCase()}`">{{ STATUS_LABELS[store.selected.status] }}</span>
          </div>
        </div>
      </div>

      <!-- Detalhes -->
      <section class="panel">
        <div class="panel__head"><span class="panel__title">Detalhes do alerta</span></div>
        <div class="panel__body">
          <p class="description">{{ store.selected.description }}</p>
          <dl class="kv">
            <div><dt>Regra</dt><dd>{{ store.selected.ruleName }}</dd></div>
            <div><dt>Ativo</dt><dd>{{ store.selected.assetName ?? '—' }}</dd></div>
            <div><dt>Usuário</dt><dd>{{ store.selected.username ?? '—' }}</dd></div>
            <div><dt>IP de origem</dt><dd class="mono nowrap">{{ store.selected.sourceIp ?? '—' }}</dd></div>
            <div><dt>Criado em</dt><dd class="mono nowrap">{{ formatDate(store.selected.createdAt) }}</dd></div>
            <div><dt>Encerrado em</dt><dd class="mono nowrap">{{ formatDate(store.selected.closedAt) }}</dd></div>
            <div class="wide"><dt>DedupKey</dt><dd class="mono mono-break">{{ store.selected.dedupKey }}</dd></div>
          </dl>
        </div>
      </section>

      <!-- Troca de status -->
      <section class="panel">
        <div class="panel__head"><span class="panel__title">Resposta / status</span></div>
        <div class="panel__body">
          <div class="status-row">
            <select class="select" v-model="selectedStatus">
              <option v-for="st in ALERT_STATUSES" :key="st" :value="st">{{ STATUS_LABELS[st] }}</option>
            </select>
            <button class="btn btn--primary" :disabled="saving" @click="saveStatus">
              {{ saving ? 'Salvando…' : 'Salvar status' }}
            </button>
          </div>
          <p v-if="successMessage" class="note note--success mt">{{ successMessage }}</p>
          <p v-if="saveError" class="note note--error mt">{{ saveError }}</p>
          <p class="hint">
            Resolver ou marcar como falso positivo registra a data de encerramento;
            reabrir (Aberto / Em análise / Contido) limpa essa data.
          </p>
        </div>
      </section>

      <!-- Playbook recomendado -->
      <section class="panel">
        <div class="panel__head"><span class="panel__title">Playbook recomendado</span></div>
        <div class="panel__body">
          <p v-if="!store.selected.recommendedPlaybookId" class="note note--empty">
            Nenhum playbook recomendado para este alerta.
          </p>
          <template v-else>
            <p class="playbook-title">
              {{ store.selected.recommendedPlaybookTitle ?? store.selected.recommendedPlaybookKey }}
            </p>
            <p v-if="playbook?.description" class="muted">{{ playbook.description }}</p>
            <ol v-if="playbook?.steps?.length" class="steps">
              <li v-for="(step, i) in playbook.steps" :key="i">{{ step }}</li>
            </ol>
            <p v-else-if="playbookError" class="note note--error">Não foi possível carregar os passos: {{ playbookError }}</p>
            <p v-else class="muted">Carregando passos…</p>
          </template>
        </div>
      </section>
    </template>

    <p v-else class="note note--empty">Alerta não encontrado.</p>
  </div>
</template>

<style scoped>
.page--narrow { max-width: 820px; }
.crumb { margin-bottom: 0.75rem; }
.badges { display: flex; gap: 0.45rem; margin-top: 0.5rem; }
.description { margin: 0 0 1.1rem; }
.status-row { display: flex; gap: 0.6rem; align-items: center; }
.status-row .select { min-width: 180px; }
.mt { margin-top: 0.75rem; }
.hint { color: var(--text-muted); font-size: 0.82rem; margin-bottom: 0; margin-top: 0.85rem; }
.playbook-title { font-weight: 650; margin: 0 0 0.25rem; }
.steps { margin: 0.6rem 0 0; padding-left: 1.25rem; line-height: 1.7; }
.steps li { padding-left: 0.2rem; }
</style>

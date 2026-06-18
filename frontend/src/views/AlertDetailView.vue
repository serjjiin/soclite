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
  <main class="container">
    <header class="page-header">
      <RouterLink class="link" to="/alerts">← Voltar para alertas</RouterLink>
      <RouterLink class="link" to="/dashboard">Dashboard</RouterLink>
    </header>

    <p v-if="store.loading">Carregando alerta…</p>
    <p v-else-if="store.error" class="error">Erro: {{ store.error }}</p>

    <template v-else-if="store.selected">
      <h1>{{ store.selected.title }}</h1>
      <div class="badges">
        <span :class="['pill', `sev-${store.selected.severity.toLowerCase()}`]">{{ store.selected.severity }}</span>
        <span :class="['pill', `st-${store.selected.status.toLowerCase()}`]">{{ STATUS_LABELS[store.selected.status] }}</span>
      </div>

      <section class="card">
        <h2>Detalhes</h2>
        <p class="description">{{ store.selected.description }}</p>
        <dl class="fields">
          <div><dt>Regra</dt><dd>{{ store.selected.ruleName }}</dd></div>
          <div><dt>Ativo</dt><dd>{{ store.selected.assetName ?? '—' }}</dd></div>
          <div><dt>Usuário</dt><dd>{{ store.selected.username ?? '—' }}</dd></div>
          <div><dt>IP de origem</dt><dd>{{ store.selected.sourceIp ?? '—' }}</dd></div>
          <div><dt>Criado em</dt><dd>{{ formatDate(store.selected.createdAt) }}</dd></div>
          <div><dt>Encerrado em</dt><dd>{{ formatDate(store.selected.closedAt) }}</dd></div>
          <div class="wide"><dt>DedupKey</dt><dd><code>{{ store.selected.dedupKey }}</code></dd></div>
        </dl>
      </section>

      <!-- Troca de status -->
      <section class="card">
        <h2>Atualizar status</h2>
        <div class="status-row">
          <select v-model="selectedStatus">
            <option v-for="st in ALERT_STATUSES" :key="st" :value="st">{{ STATUS_LABELS[st] }}</option>
          </select>
          <button class="btn primary" :disabled="saving" @click="saveStatus">
            {{ saving ? 'Salvando…' : 'Salvar status' }}
          </button>
        </div>
        <p v-if="successMessage" class="success">{{ successMessage }}</p>
        <p v-if="saveError" class="error">{{ saveError }}</p>
        <p class="hint">
          Resolver ou marcar como falso positivo preenche a data de encerramento;
          reabrir (Aberto/Em análise/Contido) limpa essa data.
        </p>
      </section>

      <!-- Playbook recomendado -->
      <section class="card">
        <h2>Playbook recomendado</h2>
        <p v-if="!store.selected.recommendedPlaybookId" class="empty">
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
          <p v-else-if="playbookError" class="error">Não foi possível carregar os passos: {{ playbookError }}</p>
          <p v-else class="muted">Carregando passos…</p>
        </template>
      </section>
    </template>

    <p v-else class="empty">Alerta não encontrado.</p>
  </main>
</template>

<style scoped>
.container {
  max-width: 760px;
  margin: 3rem auto;
  font-family: system-ui, sans-serif;
  padding: 0 1rem;
}
.page-header {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
}
.link {
  color: #1a73e8;
  text-decoration: none;
  font-weight: 600;
}
.badges {
  display: flex;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}
.card {
  border: 1px solid #ddd;
  border-radius: 8px;
  padding: 1.5rem;
  margin-top: 1.5rem;
}
.description {
  margin-top: 0;
}
.fields {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.75rem 1.5rem;
  margin: 0;
}
.fields .wide {
  grid-column: 1 / -1;
}
.fields dt {
  font-weight: 600;
  font-size: 0.8rem;
  color: #666;
}
.fields dd {
  margin: 0;
}
.fields code {
  font-size: 0.8rem;
  word-break: break-all;
}
.status-row {
  display: flex;
  gap: 0.75rem;
  align-items: center;
}
select {
  padding: 0.5rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  font: inherit;
}
.btn {
  padding: 0.5rem 1rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  background: #f5f5f5;
  cursor: pointer;
  font: inherit;
}
.btn.primary {
  background: #1a73e8;
  border-color: #1a73e8;
  color: #fff;
}
.btn:disabled { opacity: 0.6; cursor: not-allowed; }
.hint {
  color: #666;
  font-size: 0.85rem;
}
.playbook-title {
  font-weight: 600;
  margin: 0;
}
.steps {
  margin: 0.5rem 0 0;
  padding-left: 1.25rem;
  line-height: 1.6;
}
.muted { color: #666; }
.pill {
  display: inline-block;
  padding: 0.15rem 0.6rem;
  border-radius: 999px;
  font-size: 0.8rem;
  font-weight: 600;
}
.sev-low { background: #e6f4ea; color: #137333; }
.sev-medium { background: #fef7e0; color: #b06000; }
.sev-high { background: #fce8e6; color: #c5221f; }
.sev-critical { background: #c5221f; color: #fff; }
.st-open { background: #fce8e6; color: #c5221f; }
.st-inanalysis { background: #fff7e0; color: #b06000; }
.st-contained { background: #e8f0fe; color: #1a56c4; }
.st-resolved { background: #e6f4ea; color: #137333; }
.st-falsepositive { background: #eee; color: #555; }
.error { color: #c5221f; }
.success { color: #137333; }
.empty { color: #666; }
</style>

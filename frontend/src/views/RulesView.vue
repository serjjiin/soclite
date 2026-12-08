<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ALERT_SEVERITIES, type AlertSeverity } from '../api/alerts'
import { listPlaybooks, type Playbook } from '../api/playbooks'
import {
  MAX_THRESHOLD,
  MAX_WINDOW_MINUTES,
  type DetectionRule,
  extractApiError
} from '../api/rules'
import { useRulesStore } from '../stores/rules'
import { formatDate } from '../utils/format'

const store = useRulesStore()

// Playbooks para o seletor do formulário. Uma falha aqui não impede a edição dos
// demais campos: o seletor mostra só o playbook atual e um aviso.
const playbooks = ref<Playbook[]>([])
const playbooksError = ref<string | null>(null)

async function loadPlaybooks() {
  playbooksError.value = null
  try {
    playbooks.value = await listPlaybooks()
  } catch (e) {
    playbooksError.value = extractApiError(e)
  }
}

// --- Formulário de edição ------------------------------------------------------
// Limiar e janela: o v-model de <input type="number"> devolve número quando o campo
// tem um valor numérico e '' quando está vazio; a conversão final fica em parseInRange.
interface RuleForm {
  description: string
  severity: AlertSeverity
  enabled: boolean
  threshold: number | string
  timeWindowMinutes: number | string
  recommendedPlaybookId: string
}

const form = reactive<RuleForm>({
  description: '',
  severity: 'Medium',
  enabled: true,
  threshold: '',
  timeWindowMinutes: '',
  recommendedPlaybookId: ''
})
const editing = ref<DetectionRule | null>(null)

const fieldErrors = reactive<{ description?: string; threshold?: string; timeWindowMinutes?: string }>({})
const formError = ref<string | null>(null)
const successMessage = ref<string | null>(null)
const submitting = ref(false)

// Mostra o playbook atual mesmo que a lista de playbooks não tenha carregado.
const playbookOptions = computed(() => {
  const current = editing.value
  if (
    current?.recommendedPlaybookId &&
    !playbooks.value.some((p) => p.id === current.recommendedPlaybookId)
  ) {
    return [
      { id: current.recommendedPlaybookId, title: current.recommendedPlaybookTitle ?? 'Playbook atual' },
      ...playbooks.value
    ]
  }
  return playbooks.value
})

function parseInRange(value: number | string, max: number): number | null {
  const text = String(value).trim()
  const n = Number(text)
  return text !== '' && Number.isInteger(n) && n >= 1 && n <= max ? n : null
}

function clearFieldErrors() {
  fieldErrors.description = undefined
  fieldErrors.threshold = undefined
  fieldErrors.timeWindowMinutes = undefined
}

function validate(rule: DetectionRule): boolean {
  clearFieldErrors()
  let ok = true
  if (!form.description.trim()) {
    fieldErrors.description = 'Descrição é obrigatória.'
    ok = false
  }
  if (rule.usesThresholdAndWindow) {
    if (parseInRange(form.threshold, MAX_THRESHOLD) === null) {
      fieldErrors.threshold = `Use um número inteiro entre 1 e ${MAX_THRESHOLD}.`
      ok = false
    }
    if (parseInRange(form.timeWindowMinutes, MAX_WINDOW_MINUTES) === null) {
      fieldErrors.timeWindowMinutes = `Use um número inteiro entre 1 e ${MAX_WINDOW_MINUTES}.`
      ok = false
    }
  }
  return ok
}

function startEdit(rule: DetectionRule) {
  editing.value = rule
  form.description = rule.description
  form.severity = rule.severity
  form.enabled = rule.enabled
  form.threshold = rule.threshold ?? ''
  form.timeWindowMinutes = rule.timeWindowMinutes ?? ''
  form.recommendedPlaybookId = rule.recommendedPlaybookId ?? ''
  clearFieldErrors()
  formError.value = null
  successMessage.value = null
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function cancelEdit() {
  editing.value = null
  clearFieldErrors()
  formError.value = null
}

async function submit() {
  const rule = editing.value
  if (!rule) return
  formError.value = null
  successMessage.value = null
  if (!validate(rule)) return

  // Desligar uma regra faz o SOC Lite parar de detectar aquela ameaça: confirma antes.
  if (
    rule.enabled &&
    !form.enabled &&
    !window.confirm(
      `Desligar a regra "${rule.name}"? O SOC Lite deixa de gerar alertas para ` +
        `eventos ${rule.eventType} até ela ser religada.`
    )
  ) {
    return
  }

  const payload = {
    description: form.description.trim(),
    severity: form.severity,
    enabled: form.enabled,
    threshold: rule.usesThresholdAndWindow ? parseInRange(form.threshold, MAX_THRESHOLD) : null,
    timeWindowMinutes: rule.usesThresholdAndWindow
      ? parseInRange(form.timeWindowMinutes, MAX_WINDOW_MINUTES)
      : null,
    recommendedPlaybookId: form.recommendedPlaybookId || null
  }

  submitting.value = true
  try {
    await store.update(rule.id, payload)
    successMessage.value = `Regra "${rule.name}" atualizada. Vale a partir do próximo evento.`
    editing.value = null
  } catch (e) {
    formError.value = extractApiError(e)
  } finally {
    submitting.value = false
  }
}

function parameters(rule: DetectionRule): string {
  if (!rule.usesThresholdAndWindow) return '—'
  return `mais de ${rule.threshold} em ${rule.timeWindowMinutes} min`
}

onMounted(() => {
  store.load()
  loadPlaybooks()
})
</script>

<template>
  <div class="page">
    <div class="page-head">
      <div>
        <h1>Regras de detecção</h1>
        <p class="subtitle">Ajuste das regras que transformam eventos em alertas</p>
      </div>
    </div>

    <!-- Formulário de edição (só aparece ao clicar em Editar) -->
    <section v-if="editing" class="panel">
      <div class="panel__head">
        <span class="panel__title">Editar regra: {{ editing.name }}</span>
        <span class="mono muted">{{ editing.eventType }}</span>
      </div>
      <div class="panel__body">
        <!-- novalidate: as mensagens vêm do validate() em pt-BR, não do navegador. -->
        <form class="form" novalidate @submit.prevent="submit">
          <div class="field">
            <label for="severity">Severidade do alerta *</label>
            <select id="severity" class="select" v-model="form.severity">
              <option v-for="s in ALERT_SEVERITIES" :key="s" :value="s">{{ s }}</option>
            </select>
          </div>

          <div class="field">
            <label for="playbook">Playbook recomendado</label>
            <select id="playbook" class="select" v-model="form.recommendedPlaybookId">
              <option value="">Nenhum</option>
              <option v-for="p in playbookOptions" :key="p.id" :value="p.id">{{ p.title }}</option>
            </select>
            <span v-if="playbooksError" class="field-error">
              Não foi possível carregar a lista de playbooks: {{ playbooksError }}
            </span>
          </div>

          <div class="field field--check">
            <label class="check">
              <input type="checkbox" v-model="form.enabled" />
              Regra ativa
            </label>
            <span class="hint">Desligada, a regra não gera alertas.</span>
          </div>

          <template v-if="editing.usesThresholdAndWindow">
            <div class="field">
              <label for="threshold">Limiar (eventos) *</label>
              <input id="threshold" class="input" v-model="form.threshold" type="number" min="1" :max="MAX_THRESHOLD" step="1" />
              <span v-if="fieldErrors.threshold" class="field-error">{{ fieldErrors.threshold }}</span>
              <span v-else class="hint">Dispara com <b>mais de</b> N eventos na janela.</span>
            </div>

            <div class="field">
              <label for="window">Janela (minutos) *</label>
              <input id="window" class="input" v-model="form.timeWindowMinutes" type="number" min="1" :max="MAX_WINDOW_MINUTES" step="1" />
              <span v-if="fieldErrors.timeWindowMinutes" class="field-error">{{ fieldErrors.timeWindowMinutes }}</span>
              <span v-else class="hint">Até {{ MAX_WINDOW_MINUTES }} minutos (24 h).</span>
            </div>
          </template>

          <div class="field field--wide">
            <label for="description">Descrição *</label>
            <textarea id="description" class="input" v-model="form.description" rows="2" maxlength="500"></textarea>
            <span v-if="fieldErrors.description" class="field-error">{{ fieldErrors.description }}</span>
            <span v-else-if="editing.usesThresholdAndWindow" class="hint">
              Se mudar o limiar ou a janela, atualize também o texto da descrição.
            </span>
          </div>

          <div class="form-actions">
            <button type="submit" class="btn btn--primary" :disabled="submitting">
              {{ submitting ? 'Salvando…' : 'Salvar alterações' }}
            </button>
            <button type="button" class="btn" @click="cancelEdit">Cancelar</button>
          </div>

          <p v-if="formError" class="note note--error form-note">{{ formError }}</p>
        </form>
      </div>
    </section>

    <p v-if="successMessage" class="note note--success">{{ successMessage }}</p>

    <!-- Lista de regras -->
    <section class="panel">
      <div class="panel__head">
        <span class="panel__title">Regras cadastradas</span>
        <button class="btn btn--sm" :disabled="store.loading" @click="store.load">Atualizar</button>
      </div>
      <div class="panel__body--flush">
        <p v-if="store.loading" class="state-pad muted">Carregando regras…</p>
        <p v-else-if="store.error" class="note note--error state-pad">Erro: {{ store.error }}</p>
        <p v-else-if="store.rules.length === 0" class="note note--empty state-pad">Nenhuma regra cadastrada.</p>

        <div v-else class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th>Regra</th>
                <th>Severidade</th>
                <th>Parâmetros</th>
                <th>Playbook</th>
                <th>Estado</th>
                <th>Alterada em</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="rule in store.rules" :key="rule.id" :class="{ 'row--off': !rule.enabled }">
                <td>
                  <div>{{ rule.name }}</div>
                  <div class="mono muted">{{ rule.eventType }}</div>
                </td>
                <td><span class="badge" :class="`badge--sev-${rule.severity.toLowerCase()}`">{{ rule.severity }}</span></td>
                <td class="nowrap">{{ parameters(rule) }}</td>
                <td>{{ rule.recommendedPlaybookTitle ?? '—' }}</td>
                <td>
                  <span class="badge" :class="rule.enabled ? 'badge--st-resolved' : 'badge--st-open'">
                    {{ rule.enabled ? 'Ativa' : 'Desligada' }}
                  </span>
                </td>
                <td class="mono nowrap">{{ formatDate(rule.updatedAt) }}</td>
                <td><button class="btn btn--sm" @click="startEdit(rule)">Editar</button></td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </section>

    <p class="hint">
      As alterações valem a partir do próximo evento recebido; alertas já criados não
      mudam. O nome e o tipo de evento de cada regra não são editáveis.
    </p>
  </div>
</template>

<style scoped>
.form {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 1rem;
}
.field--wide { grid-column: 1 / -1; }
.field--check { justify-content: center; }
.check { display: flex; align-items: center; gap: 0.5rem; font-weight: 600; cursor: pointer; }
textarea.input { resize: vertical; font-family: inherit; }
.form-actions {
  grid-column: 1 / -1;
  display: flex;
  gap: 0.6rem;
}
.form-note { grid-column: 1 / -1; margin: 0; }
.hint { color: var(--text-muted); font-size: 0.78rem; margin-top: 0.25rem; }
.state-pad { margin: 1.1rem; }
.nowrap { white-space: nowrap; }
.row--off td { color: var(--text-muted); }
@media (max-width: 760px) {
  .form { grid-template-columns: 1fr; }
}
</style>

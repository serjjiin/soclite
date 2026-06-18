<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { RouterLink } from 'vue-router'
import {
  ASSET_TYPES,
  CRITICALITIES,
  type Asset,
  type AssetType,
  type Criticality,
  extractApiError
} from '../api/assets'
import { useAssetsStore } from '../stores/assets'

const store = useAssetsStore()

// --- Formulário (criação/edição) ---------------------------------------------
interface AssetForm {
  name: string
  type: AssetType
  ipAddress: string
  hostname: string
  criticality: Criticality
  owner: string
}

function emptyForm(): AssetForm {
  return {
    name: '',
    type: 'Server',
    ipAddress: '',
    hostname: '',
    criticality: 'Low',
    owner: ''
  }
}

const form = reactive<AssetForm>(emptyForm())
const editingId = ref<string | null>(null)
const isEditing = computed(() => editingId.value !== null)

const fieldErrors = reactive<{ name?: string; type?: string; criticality?: string; ipAddress?: string }>({})
const formError = ref<string | null>(null)
const successMessage = ref<string | null>(null)
const submitting = ref(false)

// Aparência de IPv4/IPv6 — validação leve só para melhorar a experiência.
// A validação de verdade continua no backend.
function looksLikeIp(value: string): boolean {
  const ipv4 = /^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})$/
  const match = value.match(ipv4)
  if (match) {
    return match.slice(1).every((octet) => Number(octet) <= 255)
  }
  // IPv6 simplificado: presença de ":" e apenas caracteres hex válidos.
  return /^[0-9a-fA-F:]+$/.test(value) && value.includes(':')
}

function validate(): boolean {
  fieldErrors.name = undefined
  fieldErrors.type = undefined
  fieldErrors.criticality = undefined
  fieldErrors.ipAddress = undefined

  let ok = true
  if (!form.name.trim()) {
    fieldErrors.name = 'Nome é obrigatório.'
    ok = false
  }
  if (!form.type) {
    fieldErrors.type = 'Tipo é obrigatório.'
    ok = false
  }
  if (!form.criticality) {
    fieldErrors.criticality = 'Criticidade é obrigatória.'
    ok = false
  }
  if (form.ipAddress.trim() && !looksLikeIp(form.ipAddress.trim())) {
    fieldErrors.ipAddress = 'IP com formato inválido.'
    ok = false
  }
  return ok
}

function resetForm() {
  Object.assign(form, emptyForm())
  editingId.value = null
  fieldErrors.name = undefined
  fieldErrors.type = undefined
  fieldErrors.criticality = undefined
  fieldErrors.ipAddress = undefined
  formError.value = null
}

function startEdit(asset: Asset) {
  editingId.value = asset.id
  form.name = asset.name
  form.type = asset.type
  form.ipAddress = asset.ipAddress ?? ''
  form.hostname = asset.hostname ?? ''
  form.criticality = asset.criticality
  form.owner = asset.owner ?? ''
  formError.value = null
  successMessage.value = null
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

async function submit() {
  formError.value = null
  successMessage.value = null
  if (!validate()) return

  const payload = {
    name: form.name.trim(),
    type: form.type,
    ipAddress: form.ipAddress.trim() || null,
    hostname: form.hostname.trim() || null,
    criticality: form.criticality,
    owner: form.owner.trim() || null
  }

  submitting.value = true
  try {
    if (isEditing.value && editingId.value) {
      await store.update(editingId.value, payload)
      successMessage.value = 'Ativo atualizado com sucesso.'
    } else {
      await store.create(payload)
      successMessage.value = 'Ativo criado com sucesso.'
    }
    resetForm()
  } catch (e) {
    formError.value = extractApiError(e)
  } finally {
    submitting.value = false
  }
}

async function confirmRemove(asset: Asset) {
  if (!window.confirm(`Remover o ativo "${asset.name}"? Esta ação não pode ser desfeita.`)) {
    return
  }
  formError.value = null
  successMessage.value = null
  try {
    await store.remove(asset.id)
    successMessage.value = 'Ativo removido com sucesso.'
    if (editingId.value === asset.id) resetForm()
  } catch (e) {
    formError.value = extractApiError(e)
  }
}

function formatDate(iso: string): string {
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('pt-BR')
}

onMounted(() => {
  store.load()
})
</script>

<template>
  <main class="container">
    <header class="page-header">
      <div>
        <h1>Ativos</h1>
        <p class="subtitle">Cadastro e gestão dos ativos monitorados</p>
      </div>
      <RouterLink class="link" to="/">← Voltar ao início</RouterLink>
    </header>

    <!-- Formulário de criação/edição -->
    <section class="card">
      <h2>{{ isEditing ? 'Editar ativo' : 'Novo ativo' }}</h2>

      <form class="form" @submit.prevent="submit">
        <div class="field">
          <label for="name">Nome *</label>
          <input id="name" v-model="form.name" type="text" maxlength="200" />
          <span v-if="fieldErrors.name" class="field-error">{{ fieldErrors.name }}</span>
        </div>

        <div class="field">
          <label for="type">Tipo *</label>
          <select id="type" v-model="form.type">
            <option v-for="t in ASSET_TYPES" :key="t" :value="t">{{ t }}</option>
          </select>
          <span v-if="fieldErrors.type" class="field-error">{{ fieldErrors.type }}</span>
        </div>

        <div class="field">
          <label for="criticality">Criticidade *</label>
          <select id="criticality" v-model="form.criticality">
            <option v-for="c in CRITICALITIES" :key="c" :value="c">{{ c }}</option>
          </select>
          <span v-if="fieldErrors.criticality" class="field-error">{{ fieldErrors.criticality }}</span>
        </div>

        <div class="field">
          <label for="ipAddress">IP (opcional)</label>
          <input id="ipAddress" v-model="form.ipAddress" type="text" placeholder="192.168.0.10" />
          <span v-if="fieldErrors.ipAddress" class="field-error">{{ fieldErrors.ipAddress }}</span>
        </div>

        <div class="field">
          <label for="hostname">Hostname (opcional)</label>
          <input id="hostname" v-model="form.hostname" type="text" maxlength="255" />
        </div>

        <div class="field">
          <label for="owner">Responsável (opcional)</label>
          <input id="owner" v-model="form.owner" type="text" maxlength="200" />
        </div>

        <div class="form-actions">
          <button type="submit" class="btn primary" :disabled="submitting">
            {{ submitting ? 'Salvando…' : isEditing ? 'Salvar alterações' : 'Criar ativo' }}
          </button>
          <button v-if="isEditing" type="button" class="btn" @click="resetForm">Cancelar</button>
        </div>

        <p v-if="formError" class="error">{{ formError }}</p>
        <p v-if="successMessage" class="success">{{ successMessage }}</p>
      </form>
    </section>

    <!-- Lista de ativos -->
    <section class="card">
      <div class="list-header">
        <h2>Ativos cadastrados</h2>
        <button class="btn" :disabled="store.loading" @click="store.load">Recarregar</button>
      </div>

      <p v-if="store.loading">Carregando ativos…</p>
      <p v-else-if="store.error" class="error">Erro: {{ store.error }}</p>
      <p v-else-if="store.assets.length === 0" class="empty">Nenhum ativo cadastrado ainda.</p>

      <div v-else class="table-wrapper">
        <table>
          <thead>
            <tr>
              <th>Nome</th>
              <th>Tipo</th>
              <th>IP</th>
              <th>Hostname</th>
              <th>Criticidade</th>
              <th>Responsável</th>
              <th>Criado em</th>
              <th>Ações</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="asset in store.assets" :key="asset.id">
              <td>{{ asset.name }}</td>
              <td>{{ asset.type }}</td>
              <td>{{ asset.ipAddress ?? '—' }}</td>
              <td>{{ asset.hostname ?? '—' }}</td>
              <td>
                <span :class="['pill', `crit-${asset.criticality.toLowerCase()}`]">
                  {{ asset.criticality }}
                </span>
              </td>
              <td>{{ asset.owner ?? '—' }}</td>
              <td>{{ formatDate(asset.createdAt) }}</td>
              <td class="actions">
                <button class="btn small" @click="startEdit(asset)">Editar</button>
                <button class="btn small danger" @click="confirmRemove(asset)">Remover</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </main>
</template>

<style scoped>
.container {
  max-width: 960px;
  margin: 3rem auto;
  font-family: system-ui, sans-serif;
  padding: 0 1rem;
}
.page-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
}
.subtitle {
  color: #666;
  margin-top: -0.5rem;
}
.link {
  color: #1a73e8;
  text-decoration: none;
  white-space: nowrap;
}
.card {
  border: 1px solid #ddd;
  border-radius: 8px;
  padding: 1.5rem;
  margin-top: 1.5rem;
}
.form {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 1rem;
}
.field {
  display: flex;
  flex-direction: column;
}
.field label {
  font-weight: 600;
  margin-bottom: 0.25rem;
  font-size: 0.9rem;
}
.field input,
.field select {
  padding: 0.5rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  font: inherit;
}
.field-error {
  color: #c5221f;
  font-size: 0.8rem;
  margin-top: 0.25rem;
}
.form-actions {
  grid-column: 1 / -1;
  display: flex;
  gap: 0.75rem;
}
.btn {
  padding: 0.5rem 1rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  background: #f5f5f5;
  cursor: pointer;
  font: inherit;
}
.btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}
.btn.primary {
  background: #1a73e8;
  border-color: #1a73e8;
  color: #fff;
}
.btn.small {
  padding: 0.3rem 0.6rem;
  font-size: 0.85rem;
}
.btn.danger {
  color: #c5221f;
  border-color: #f0b3b1;
}
.list-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.table-wrapper {
  overflow-x: auto;
}
table {
  width: 100%;
  border-collapse: collapse;
  margin-top: 0.5rem;
}
th,
td {
  text-align: left;
  padding: 0.5rem;
  border-bottom: 1px solid #eee;
  font-size: 0.9rem;
}
th {
  color: #555;
}
.actions {
  display: flex;
  gap: 0.5rem;
}
.pill {
  display: inline-block;
  padding: 0.15rem 0.6rem;
  border-radius: 999px;
  font-size: 0.8rem;
  font-weight: 600;
}
.crit-low {
  background: #e6f4ea;
  color: #137333;
}
.crit-medium {
  background: #fef7e0;
  color: #b06000;
}
.crit-high {
  background: #fce8e6;
  color: #c5221f;
}
.crit-critical {
  background: #c5221f;
  color: #fff;
}
.error {
  color: #c5221f;
  grid-column: 1 / -1;
}
.success {
  color: #137333;
  grid-column: 1 / -1;
}
.empty {
  color: #666;
}
@media (max-width: 640px) {
  .form {
    grid-template-columns: 1fr;
  }
}
</style>

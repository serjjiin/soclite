<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import {
  ASSET_TYPES,
  CRITICALITIES,
  type Asset,
  type AssetType,
  type Criticality,
  extractApiError
} from '../api/assets'
import { useAssetsStore } from '../stores/assets'
import { formatDate } from '../utils/format'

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

onMounted(() => {
  store.load()
})
</script>

<template>
  <div class="page">
    <div class="page-head">
      <div>
        <h1>Ativos</h1>
        <p class="subtitle">Inventário dos ativos monitorados e sua criticidade</p>
      </div>
    </div>

    <!-- Formulário de criação/edição -->
    <section class="panel">
      <div class="panel__head">
        <span class="panel__title">{{ isEditing ? 'Editar ativo' : 'Novo ativo' }}</span>
      </div>
      <div class="panel__body">
        <form class="form" @submit.prevent="submit">
          <div class="field">
            <label for="name">Nome *</label>
            <input id="name" class="input" v-model="form.name" type="text" maxlength="200" />
            <span v-if="fieldErrors.name" class="field-error">{{ fieldErrors.name }}</span>
          </div>

          <div class="field">
            <label for="type">Tipo *</label>
            <select id="type" class="select" v-model="form.type">
              <option v-for="t in ASSET_TYPES" :key="t" :value="t">{{ t }}</option>
            </select>
            <span v-if="fieldErrors.type" class="field-error">{{ fieldErrors.type }}</span>
          </div>

          <div class="field">
            <label for="criticality">Criticidade *</label>
            <select id="criticality" class="select" v-model="form.criticality">
              <option v-for="c in CRITICALITIES" :key="c" :value="c">{{ c }}</option>
            </select>
            <span v-if="fieldErrors.criticality" class="field-error">{{ fieldErrors.criticality }}</span>
          </div>

          <div class="field">
            <label for="ipAddress">IP (opcional)</label>
            <input id="ipAddress" class="input" v-model="form.ipAddress" type="text" placeholder="192.168.0.10" />
            <span v-if="fieldErrors.ipAddress" class="field-error">{{ fieldErrors.ipAddress }}</span>
          </div>

          <div class="field">
            <label for="hostname">Hostname (opcional)</label>
            <input id="hostname" class="input" v-model="form.hostname" type="text" maxlength="255" />
          </div>

          <div class="field">
            <label for="owner">Responsável (opcional)</label>
            <input id="owner" class="input" v-model="form.owner" type="text" maxlength="200" />
          </div>

          <div class="form-actions">
            <button type="submit" class="btn btn--primary" :disabled="submitting">
              {{ submitting ? 'Salvando…' : isEditing ? 'Salvar alterações' : 'Criar ativo' }}
            </button>
            <button v-if="isEditing" type="button" class="btn" @click="resetForm">Cancelar</button>
          </div>

          <p v-if="formError" class="note note--error form-note">{{ formError }}</p>
          <p v-if="successMessage" class="note note--success form-note">{{ successMessage }}</p>
        </form>
      </div>
    </section>

    <!-- Lista de ativos -->
    <section class="panel">
      <div class="panel__head">
        <span class="panel__title">Ativos cadastrados</span>
        <button class="btn btn--sm" :disabled="store.loading" @click="store.load">Atualizar</button>
      </div>
      <div class="panel__body--flush">
        <p v-if="store.loading" class="state-pad muted">Carregando ativos…</p>
        <p v-else-if="store.error" class="note note--error state-pad">Erro: {{ store.error }}</p>
        <p v-else-if="store.assets.length === 0" class="note note--empty state-pad">Nenhum ativo cadastrado ainda.</p>

        <div v-else class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th>Nome</th>
                <th>Tipo</th>
                <th>IP</th>
                <th>Hostname</th>
                <th>Criticidade</th>
                <th>Responsável</th>
                <th>Criado em</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="asset in store.assets" :key="asset.id">
                <td>{{ asset.name }}</td>
                <td>{{ asset.type }}</td>
                <td class="mono nowrap">{{ asset.ipAddress ?? '—' }}</td>
                <td class="mono nowrap">{{ asset.hostname ?? '—' }}</td>
                <td><span class="badge" :class="`badge--sev-${asset.criticality.toLowerCase()}`">{{ asset.criticality }}</span></td>
                <td>{{ asset.owner ?? '—' }}</td>
                <td class="mono nowrap">{{ formatDate(asset.createdAt) }}</td>
                <td class="actions">
                  <button class="btn btn--sm" @click="startEdit(asset)">Editar</button>
                  <button class="btn btn--sm btn--danger" @click="confirmRemove(asset)">Remover</button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </section>
  </div>
</template>

<style scoped>
.form {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 1rem;
}
.form-actions {
  grid-column: 1 / -1;
  display: flex;
  gap: 0.6rem;
}
.form-note { grid-column: 1 / -1; margin: 0; }
.state-pad { margin: 1.1rem; }
.actions { display: flex; gap: 0.4rem; }
.nowrap { white-space: nowrap; }
@media (max-width: 760px) {
  .form { grid-template-columns: 1fr; }
}
</style>

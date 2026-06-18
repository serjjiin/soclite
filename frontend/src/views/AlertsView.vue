<script setup lang="ts">
import { onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import { ALERT_SEVERITIES, ALERT_STATUSES, STATUS_LABELS } from '../api/alerts'
import { useAlertsStore } from '../stores/alerts'
import { formatDate } from '../utils/format'

const store = useAlertsStore()

function applyFilters() {
  store.loadAlerts()
}

function clearAndReload() {
  store.clearFilters()
  store.loadAlerts()
}

onMounted(() => {
  store.loadAlerts()
})
</script>

<template>
  <div class="page">
    <div class="page-head">
      <div>
        <h1>Alertas</h1>
        <p class="subtitle">Triagem e resposta a alertas gerados pelo motor de regras</p>
      </div>
    </div>

    <section class="panel">
      <div class="panel__head filters">
        <div class="field">
          <label for="status">Status</label>
          <select id="status" class="select" v-model="store.filters.status" @change="applyFilters">
            <option value="">Todos</option>
            <option v-for="st in ALERT_STATUSES" :key="st" :value="st">{{ STATUS_LABELS[st] }}</option>
          </select>
        </div>
        <div class="field">
          <label for="severity">Severidade</label>
          <select id="severity" class="select" v-model="store.filters.severity" @change="applyFilters">
            <option value="">Todas</option>
            <option v-for="sev in ALERT_SEVERITIES" :key="sev" :value="sev">{{ sev }}</option>
          </select>
        </div>
        <div class="filter-actions">
          <button class="btn btn--sm" @click="clearAndReload">Limpar filtros</button>
          <button class="btn btn--sm" :disabled="store.loading" @click="store.loadAlerts">Atualizar</button>
        </div>
      </div>

      <div class="panel__body--flush">
        <p v-if="store.loading" class="state-pad muted">Carregando alertas…</p>
        <p v-else-if="store.error" class="note note--error state-pad">Erro: {{ store.error }}</p>
        <p v-else-if="store.alerts.length === 0" class="note note--empty state-pad">
          Nenhum alerta encontrado. Dispare a Regra 1 enviando 6 eventos LoginFailed para o mesmo usuário.
        </p>

        <div v-else class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th>Severidade</th>
                <th>Título</th>
                <th>Status</th>
                <th>Ativo</th>
                <th>Usuário</th>
                <th>IP origem</th>
                <th>Criado em</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="a in store.alerts" :key="a.id">
                <td><span class="badge" :class="`badge--sev-${a.severity.toLowerCase()}`">{{ a.severity }}</span></td>
                <td>{{ a.title }}</td>
                <td><span class="badge" :class="`badge--st-${a.status.toLowerCase()}`">{{ STATUS_LABELS[a.status] }}</span></td>
                <td>{{ a.assetName ?? '—' }}</td>
                <td>{{ a.username ?? '—' }}</td>
                <td class="mono nowrap">{{ a.sourceIp ?? '—' }}</td>
                <td class="mono nowrap">{{ formatDate(a.createdAt) }}</td>
                <td><RouterLink :to="`/alerts/${a.id}`">Detalhe →</RouterLink></td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </section>
  </div>
</template>

<style scoped>
.filters {
  flex-wrap: wrap;
  align-items: flex-end;
  gap: 1rem;
}
.filter-actions { display: flex; gap: 0.5rem; margin-left: auto; }
.state-pad { margin: 1.1rem; }
.nowrap { white-space: nowrap; }
</style>

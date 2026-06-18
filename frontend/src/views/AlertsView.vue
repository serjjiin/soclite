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
  <main class="container">
    <header class="page-header">
      <div>
        <h1>Alertas</h1>
        <p class="subtitle">Alertas gerados pelo motor de regras</p>
      </div>
      <nav class="links">
        <RouterLink class="link" to="/">Início</RouterLink>
        <RouterLink class="link" to="/dashboard">Dashboard</RouterLink>
      </nav>
    </header>

    <!-- Filtros -->
    <section class="filters">
      <div class="field">
        <label for="status">Status</label>
        <select id="status" v-model="store.filters.status" @change="applyFilters">
          <option value="">Todos</option>
          <option v-for="st in ALERT_STATUSES" :key="st" :value="st">{{ STATUS_LABELS[st] }}</option>
        </select>
      </div>
      <div class="field">
        <label for="severity">Severidade</label>
        <select id="severity" v-model="store.filters.severity" @change="applyFilters">
          <option value="">Todas</option>
          <option v-for="sev in ALERT_SEVERITIES" :key="sev" :value="sev">{{ sev }}</option>
        </select>
      </div>
      <div class="filter-actions">
        <button class="btn" @click="clearAndReload">Limpar filtros</button>
        <button class="btn" :disabled="store.loading" @click="store.loadAlerts">Atualizar</button>
      </div>
    </section>

    <p v-if="store.loading">Carregando alertas…</p>
    <p v-else-if="store.error" class="error">Erro: {{ store.error }}</p>
    <p v-else-if="store.alerts.length === 0" class="empty">
      Nenhum alerta encontrado. Dispare a Regra 1 enviando 6 eventos LoginFailed para o mesmo usuário.
    </p>

    <div v-else class="table-wrapper">
      <table>
        <thead>
          <tr>
            <th>Título</th>
            <th>Severidade</th>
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
            <td>{{ a.title }}</td>
            <td><span :class="['pill', `sev-${a.severity.toLowerCase()}`]">{{ a.severity }}</span></td>
            <td><span :class="['pill', `st-${a.status.toLowerCase()}`]">{{ STATUS_LABELS[a.status] }}</span></td>
            <td>{{ a.assetName ?? '—' }}</td>
            <td>{{ a.username ?? '—' }}</td>
            <td>{{ a.sourceIp ?? '—' }}</td>
            <td>{{ formatDate(a.createdAt) }}</td>
            <td><RouterLink class="link" :to="`/alerts/${a.id}`">Detalhe →</RouterLink></td>
          </tr>
        </tbody>
      </table>
    </div>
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
.links {
  display: flex;
  gap: 1rem;
  white-space: nowrap;
}
.link {
  color: #1a73e8;
  text-decoration: none;
  font-weight: 600;
}
.filters {
  display: flex;
  align-items: flex-end;
  gap: 1rem;
  flex-wrap: wrap;
  border: 1px solid #ddd;
  border-radius: 8px;
  padding: 1rem;
  margin: 1.5rem 0;
}
.field {
  display: flex;
  flex-direction: column;
}
.field label {
  font-weight: 600;
  font-size: 0.85rem;
  margin-bottom: 0.25rem;
}
.field select {
  padding: 0.5rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  font: inherit;
}
.filter-actions {
  display: flex;
  gap: 0.5rem;
  margin-left: auto;
}
.btn {
  padding: 0.5rem 1rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  background: #f5f5f5;
  cursor: pointer;
  font: inherit;
}
.btn:disabled { opacity: 0.6; cursor: not-allowed; }
.table-wrapper { overflow-x: auto; }
table {
  width: 100%;
  border-collapse: collapse;
}
th, td {
  text-align: left;
  padding: 0.5rem;
  border-bottom: 1px solid #eee;
  font-size: 0.9rem;
}
th { color: #555; }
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
.empty { color: #666; }
</style>

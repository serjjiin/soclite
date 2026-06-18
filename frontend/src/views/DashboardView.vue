<script setup lang="ts">
import { onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import { ALERT_SEVERITIES, ALERT_STATUSES, STATUS_LABELS } from '../api/alerts'
import { useAlertsStore } from '../stores/alerts'
import { formatDate } from '../utils/format'

const store = useAlertsStore()

onMounted(() => {
  store.loadSummary()
})
</script>

<template>
  <main class="container">
    <header class="page-header">
      <div>
        <h1>Dashboard</h1>
        <p class="subtitle">Resumo de eventos e alertas</p>
      </div>
      <nav class="links">
        <RouterLink class="link" to="/">Início</RouterLink>
        <RouterLink class="link" to="/alerts">Ver alertas →</RouterLink>
      </nav>
    </header>

    <div class="toolbar">
      <button class="btn" :disabled="store.loading" @click="store.loadSummary">Atualizar</button>
      <span v-if="store.loading" class="muted">Carregando…</span>
    </div>

    <p v-if="store.error" class="error">Erro: {{ store.error }}</p>

    <template v-if="store.summary">
      <!-- Contadores principais -->
      <section class="cards">
        <div class="metric"><span class="metric-value">{{ store.summary.totalEvents }}</span><span class="metric-label">Eventos</span></div>
        <div class="metric"><span class="metric-value">{{ store.summary.totalAlerts }}</span><span class="metric-label">Alertas</span></div>
        <div class="metric"><span class="metric-value">{{ store.summary.openAlerts }}</span><span class="metric-label">Abertos</span></div>
        <div class="metric"><span class="metric-value">{{ store.summary.inAnalysisAlerts }}</span><span class="metric-label">Em análise</span></div>
        <div class="metric danger"><span class="metric-value">{{ store.summary.criticalAlerts }}</span><span class="metric-label">Críticos</span></div>
        <div class="metric warn"><span class="metric-value">{{ store.summary.highAlerts }}</span><span class="metric-label">Altos</span></div>
        <div class="metric"><span class="metric-value">{{ store.summary.eventsLast24h }}</span><span class="metric-label">Eventos 24h</span></div>
        <div class="metric"><span class="metric-value">{{ store.summary.alertsLast24h }}</span><span class="metric-label">Alertas 24h</span></div>
      </section>

      <div class="two-col">
        <!-- Alertas por severidade -->
        <section class="card">
          <h2>Por severidade</h2>
          <ul class="breakdown">
            <li v-for="sev in ALERT_SEVERITIES" :key="sev">
              <span :class="['pill', `sev-${sev.toLowerCase()}`]">{{ sev }}</span>
              <span class="count">{{ store.summary.alertsBySeverity[sev] ?? 0 }}</span>
            </li>
          </ul>
        </section>

        <!-- Alertas por status -->
        <section class="card">
          <h2>Por status</h2>
          <ul class="breakdown">
            <li v-for="st in ALERT_STATUSES" :key="st">
              <span :class="['pill', `st-${st.toLowerCase()}`]">{{ STATUS_LABELS[st] }}</span>
              <span class="count">{{ store.summary.alertsByStatus[st] ?? 0 }}</span>
            </li>
          </ul>
        </section>
      </div>

      <!-- Últimos alertas -->
      <section class="card">
        <h2>Últimos alertas</h2>
        <p v-if="store.summary.latestAlerts.length === 0" class="empty">
          Nenhum alerta ainda. Dispare a Regra 1 enviando 6 eventos LoginFailed para o mesmo usuário.
        </p>
        <ul v-else class="latest">
          <li v-for="a in store.summary.latestAlerts" :key="a.id">
            <RouterLink class="latest-link" :to="`/alerts/${a.id}`">
              <span :class="['pill', `sev-${a.severity.toLowerCase()}`]">{{ a.severity }}</span>
              <span class="latest-title">{{ a.title }}</span>
            </RouterLink>
            <span class="latest-meta">
              <span :class="['pill', `st-${a.status.toLowerCase()}`]">{{ STATUS_LABELS[a.status] }}</span>
              {{ formatDate(a.createdAt) }}
            </span>
          </li>
        </ul>
      </section>
    </template>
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
.toolbar {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin: 1rem 0;
}
.muted {
  color: #666;
}
.cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(110px, 1fr));
  gap: 0.75rem;
}
.metric {
  border: 1px solid #ddd;
  border-radius: 8px;
  padding: 1rem;
  display: flex;
  flex-direction: column;
  align-items: center;
}
.metric-value {
  font-size: 1.6rem;
  font-weight: 700;
}
.metric-label {
  color: #666;
  font-size: 0.85rem;
}
.metric.danger .metric-value {
  color: #c5221f;
}
.metric.warn .metric-value {
  color: #b06000;
}
.two-col {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1rem;
}
.card {
  border: 1px solid #ddd;
  border-radius: 8px;
  padding: 1.5rem;
  margin-top: 1rem;
}
.breakdown {
  list-style: none;
  padding: 0;
  margin: 0;
}
.breakdown li {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.4rem 0;
  border-bottom: 1px solid #eee;
}
.count {
  font-weight: 700;
}
.latest {
  list-style: none;
  padding: 0;
  margin: 0;
}
.latest li {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding: 0.5rem 0;
  border-bottom: 1px solid #eee;
}
.latest-link {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  text-decoration: none;
  color: #1a73e8;
}
.latest-title {
  color: #222;
}
.latest-meta {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  color: #666;
  font-size: 0.85rem;
  white-space: nowrap;
}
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
.btn {
  padding: 0.5rem 1rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  background: #f5f5f5;
  cursor: pointer;
  font: inherit;
}
.btn:disabled { opacity: 0.6; cursor: not-allowed; }
.error { color: #c5221f; }
.empty { color: #666; }
@media (max-width: 640px) {
  .two-col { grid-template-columns: 1fr; }
}
</style>

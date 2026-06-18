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
  <div class="page">
    <div class="page-head">
      <div>
        <h1>Dashboard</h1>
        <p class="subtitle">Resumo operacional de eventos e alertas</p>
      </div>
      <div class="toolbar">
        <span v-if="store.loading" class="muted">Carregando…</span>
        <button class="btn btn--sm" :disabled="store.loading" @click="store.loadSummary">Atualizar</button>
      </div>
    </div>

    <p v-if="store.error" class="note note--error">Erro: {{ store.error }}</p>

    <template v-if="store.summary">
      <!-- Indicadores principais -->
      <section class="metric-grid">
        <div class="metric metric--accent">
          <div class="metric__value">{{ store.summary.totalEvents }}</div>
          <div class="metric__label">Eventos</div>
        </div>
        <div class="metric metric--accent">
          <div class="metric__value">{{ store.summary.totalAlerts }}</div>
          <div class="metric__label">Alertas</div>
        </div>
        <div class="metric">
          <div class="metric__value">{{ store.summary.openAlerts }}</div>
          <div class="metric__label">Abertos</div>
        </div>
        <div class="metric">
          <div class="metric__value">{{ store.summary.inAnalysisAlerts }}</div>
          <div class="metric__label">Em análise</div>
        </div>
        <div class="metric metric--critical">
          <div class="metric__value">{{ store.summary.criticalAlerts }}</div>
          <div class="metric__label">Críticos</div>
        </div>
        <div class="metric metric--high">
          <div class="metric__value">{{ store.summary.highAlerts }}</div>
          <div class="metric__label">Altos</div>
        </div>
        <div class="metric">
          <div class="metric__value">{{ store.summary.eventsLast24h }}</div>
          <div class="metric__label">Eventos 24h</div>
        </div>
        <div class="metric">
          <div class="metric__value">{{ store.summary.alertsLast24h }}</div>
          <div class="metric__label">Alertas 24h</div>
        </div>
      </section>

      <div class="grid-2">
        <!-- Por severidade -->
        <section class="panel">
          <div class="panel__head"><span class="panel__title">Alertas por severidade</span></div>
          <div class="panel__body--flush">
            <ul class="breakdown">
              <li v-for="sev in ALERT_SEVERITIES" :key="sev">
                <span class="bk-label"><span class="dot" :class="`dot--${sev.toLowerCase()}`"></span>{{ sev }}</span>
                <span class="bk-count">{{ store.summary.alertsBySeverity[sev] ?? 0 }}</span>
              </li>
            </ul>
          </div>
        </section>

        <!-- Por status -->
        <section class="panel">
          <div class="panel__head"><span class="panel__title">Alertas por status</span></div>
          <div class="panel__body--flush">
            <ul class="breakdown">
              <li v-for="st in ALERT_STATUSES" :key="st">
                <span class="bk-label"><span class="badge" :class="`badge--st-${st.toLowerCase()}`">{{ STATUS_LABELS[st] }}</span></span>
                <span class="bk-count">{{ store.summary.alertsByStatus[st] ?? 0 }}</span>
              </li>
            </ul>
          </div>
        </section>
      </div>

      <!-- Últimos alertas -->
      <section class="panel">
        <div class="panel__head">
          <span class="panel__title">Últimos alertas</span>
          <RouterLink class="btn btn--sm btn--ghost" to="/alerts">Ver todos →</RouterLink>
        </div>
        <div class="panel__body--flush">
          <p v-if="store.summary.latestAlerts.length === 0" class="note note--empty empty-pad">
            Nenhum alerta ainda. Dispare a Regra 1 enviando 6 eventos LoginFailed para o mesmo usuário.
          </p>
          <div v-else class="table-wrap">
            <table class="table">
              <thead>
                <tr><th>Severidade</th><th>Título</th><th>Status</th><th>Criado em</th><th></th></tr>
              </thead>
              <tbody>
                <tr v-for="a in store.summary.latestAlerts" :key="a.id">
                  <td><span class="badge" :class="`badge--sev-${a.severity.toLowerCase()}`">{{ a.severity }}</span></td>
                  <td>{{ a.title }}</td>
                  <td><span class="badge" :class="`badge--st-${a.status.toLowerCase()}`">{{ STATUS_LABELS[a.status] }}</span></td>
                  <td class="mono nowrap">{{ formatDate(a.createdAt) }}</td>
                  <td><RouterLink :to="`/alerts/${a.id}`">Detalhe →</RouterLink></td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
.grid-2 {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1.25rem;
}
.breakdown { list-style: none; margin: 0; padding: 0; }
.breakdown li {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.55rem 1.1rem;
  border-bottom: 1px solid var(--border);
}
.breakdown li:last-child { border-bottom: none; }
.bk-label { display: inline-flex; align-items: center; gap: 0.5rem; }
.bk-count { font-weight: 700; font-variant-numeric: tabular-nums; }
.nowrap { white-space: nowrap; }
.empty-pad { margin: 1.1rem; }
@media (max-width: 760px) {
  .grid-2 { grid-template-columns: 1fr; }
}
</style>

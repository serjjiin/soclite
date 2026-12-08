<script setup lang="ts">
import { onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import { useHealthStore } from '../stores/health'

const healthStore = useHealthStore()

const entries = [
  {
    to: '/dashboard',
    title: 'Dashboard',
    desc: 'Indicadores operacionais de eventos e alertas em tempo quase real.',
    mark: '▤'
  },
  {
    to: '/alerts',
    title: 'Alertas',
    desc: 'Triagem de alertas, análise e resposta orientada por playbook.',
    mark: '⚑'
  },
  {
    to: '/assets',
    title: 'Ativos',
    desc: 'Inventário dos ativos monitorados e sua criticidade.',
    mark: '▦'
  },
  {
    to: '/rules',
    title: 'Regras',
    desc: 'Ajuste das regras de detecção: ligar, desligar, severidade e limiares.',
    mark: '⚙'
  }
]

onMounted(() => {
  healthStore.checkHealth()
})
</script>

<template>
  <div class="page">
    <div class="page-head">
      <div>
        <h1>Centro de Operações de Segurança</h1>
        <p class="subtitle">Monitoramento de eventos, detecção e resposta a incidentes</p>
      </div>
      <span
        class="badge"
        :class="healthStore.online ? 'badge--st-resolved' : 'badge--st-open'"
      >
        <span class="dot" :class="healthStore.online ? 'dot--low' : 'dot--critical'"></span>
        {{ healthStore.loading ? 'Verificando…' : healthStore.online ? 'API online' : 'API offline' }}
      </span>
    </div>

    <!-- Cartões de entrada -->
    <section class="entry-grid">
      <RouterLink v-for="e in entries" :key="e.to" class="entry" :to="e.to">
        <span class="entry__mark">{{ e.mark }}</span>
        <span class="entry__title">{{ e.title }}</span>
        <span class="entry__desc">{{ e.desc }}</span>
        <span class="entry__cta">Abrir →</span>
      </RouterLink>
    </section>

    <!-- Status da plataforma -->
    <section class="panel">
      <div class="panel__head">
        <span class="panel__title">Status da plataforma</span>
        <button class="btn btn--sm" :disabled="healthStore.loading" @click="healthStore.checkHealth">
          Atualizar
        </button>
      </div>
      <div class="panel__body">
        <p v-if="healthStore.error" class="note note--error">Erro: {{ healthStore.error }}</p>
        <dl v-if="healthStore.health" class="kv">
          <div><dt>Serviço</dt><dd>{{ healthStore.health.service }}</dd></div>
          <div><dt>Hora (UTC)</dt><dd class="mono">{{ healthStore.health.timeUtc }}</dd></div>
          <div><dt>Timezone de negócio</dt><dd>{{ healthStore.health.businessTimezone }}</dd></div>
          <div>
            <dt>Banco de dados</dt>
            <dd>{{ healthStore.health.databaseConfigured ? 'Configurado' : 'Não configurado' }}</dd>
          </div>
          <div>
            <dt>API key de ingestão</dt>
            <dd>{{ healthStore.health.ingestionApiKeyConfigured ? 'Configurada' : 'Não configurada' }}</dd>
          </div>
        </dl>
        <p v-else-if="!healthStore.loading" class="note note--empty">Sem dados de status.</p>
      </div>
    </section>
  </div>
</template>

<style scoped>
.entry-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
  gap: 1rem;
  margin-bottom: 1.25rem;
}
.entry {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  padding: 1.2rem;
  background: var(--surface);
  border: 1px solid var(--border);
  border-radius: var(--radius);
  box-shadow: var(--shadow);
  color: var(--text);
  transition: border-color 0.12s, box-shadow 0.12s;
}
.entry:hover {
  text-decoration: none;
  border-color: var(--accent);
  box-shadow: var(--shadow-raised);
}
.entry__mark {
  font-size: 1.2rem;
  color: var(--accent);
  margin-bottom: 0.25rem;
}
.entry__title { font-size: 1.05rem; font-weight: 650; }
.entry__desc { color: var(--text-muted); font-size: 0.85rem; flex: 1; }
.entry__cta { color: var(--accent); font-size: 0.85rem; font-weight: 600; }
</style>

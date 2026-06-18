<script setup lang="ts">
import { onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import { useHealthStore } from '../stores/health'

const healthStore = useHealthStore()

onMounted(() => {
  healthStore.checkHealth()
})
</script>

<template>
  <main class="container">
    <h1>SOC Lite</h1>
    <p class="subtitle">Monitoramento básico de eventos de segurança</p>

    <nav class="nav">
      <RouterLink class="nav-link" to="/dashboard">Dashboard</RouterLink>
      <RouterLink class="nav-link" to="/alerts">Alertas</RouterLink>
      <RouterLink class="nav-link" to="/assets">Ativos</RouterLink>
    </nav>

    <section class="status-card">
      <h2>Status da API</h2>

      <p v-if="healthStore.loading">Verificando…</p>

      <template v-else>
        <p :class="['badge', healthStore.online ? 'online' : 'offline']">
          {{ healthStore.online ? 'API online' : 'API offline' }}
        </p>

        <ul v-if="healthStore.health" class="details">
          <li>Serviço: {{ healthStore.health.service }}</li>
          <li>Hora (UTC): {{ healthStore.health.timeUtc }}</li>
          <li>Timezone de negócio: {{ healthStore.health.businessTimezone }}</li>
          <li>Banco configurado: {{ healthStore.health.databaseConfigured ? 'sim' : 'não' }}</li>
          <li>
            API key de ingestão configurada:
            {{ healthStore.health.ingestionApiKeyConfigured ? 'sim' : 'não' }}
          </li>
        </ul>

        <p v-if="healthStore.error" class="error">Erro: {{ healthStore.error }}</p>
      </template>

      <button class="retry" @click="healthStore.checkHealth">Recarregar</button>
    </section>
  </main>
</template>

<style scoped>
.container {
  max-width: 640px;
  margin: 4rem auto;
  font-family: system-ui, sans-serif;
  padding: 0 1rem;
}
.subtitle {
  color: #666;
  margin-top: -0.5rem;
}
.nav {
  margin-top: 1rem;
  display: flex;
  gap: 1.25rem;
}
.nav-link {
  color: #1a73e8;
  text-decoration: none;
  font-weight: 600;
}
.status-card {
  border: 1px solid #ddd;
  border-radius: 8px;
  padding: 1.5rem;
  margin-top: 2rem;
}
.badge {
  display: inline-block;
  padding: 0.25rem 0.75rem;
  border-radius: 999px;
  font-weight: 600;
}
.badge.online {
  background: #e6f4ea;
  color: #137333;
}
.badge.offline {
  background: #fce8e6;
  color: #c5221f;
}
.details {
  margin-top: 1rem;
  line-height: 1.6;
}
.error {
  color: #c5221f;
}
.retry {
  margin-top: 1rem;
  padding: 0.5rem 1rem;
  cursor: pointer;
}
</style>

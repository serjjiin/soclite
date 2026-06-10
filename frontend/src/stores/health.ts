import { defineStore } from 'pinia'
import { ref } from 'vue'
import apiClient from '../api/client'

export interface HealthStatus {
  status: string
  service: string
  timeUtc: string
  businessTimezone: string
  databaseConfigured: boolean
  ingestionApiKeyConfigured: boolean
}

export const useHealthStore = defineStore('health', () => {
  const health = ref<HealthStatus | null>(null)
  const online = ref(false)
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function checkHealth() {
    loading.value = true
    error.value = null
    try {
      const { data } = await apiClient.get<HealthStatus>('/health')
      health.value = data
      online.value = data.status === 'ok'
    } catch (e) {
      online.value = false
      health.value = null
      error.value = e instanceof Error ? e.message : 'Erro desconhecido'
    } finally {
      loading.value = false
    }
  }

  return { health, online, loading, error, checkHealth }
})

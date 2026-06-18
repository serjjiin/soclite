import { defineStore } from 'pinia'
import { reactive, ref } from 'vue'
import {
  type Alert,
  type AlertFilters,
  type AlertStatus,
  type DashboardSummary,
  extractApiError,
  getAlert,
  getDashboardSummary,
  listAlerts,
  updateAlertStatus
} from '../api/alerts'

// Store de alertas e dashboard. Mantém o padrão Pinia (setup store) já usado em
// stores/health.ts e stores/assets.ts. Concentra summary, lista, alerta
// selecionado, filtros e estados de loading/erro.
export const useAlertsStore = defineStore('alerts', () => {
  const summary = ref<DashboardSummary | null>(null)
  const alerts = ref<Alert[]>([])
  const selected = ref<Alert | null>(null)
  const loading = ref(false)
  const error = ref<string | null>(null)
  const filters = reactive<AlertFilters>({ status: '', severity: '' })

  async function loadSummary() {
    loading.value = true
    error.value = null
    try {
      summary.value = await getDashboardSummary()
    } catch (e) {
      error.value = extractApiError(e)
    } finally {
      loading.value = false
    }
  }

  async function loadAlerts() {
    loading.value = true
    error.value = null
    try {
      alerts.value = await listAlerts(filters)
    } catch (e) {
      error.value = extractApiError(e)
    } finally {
      loading.value = false
    }
  }

  async function loadAlert(id: string) {
    loading.value = true
    error.value = null
    selected.value = null
    try {
      selected.value = await getAlert(id)
    } catch (e) {
      error.value = extractApiError(e)
    } finally {
      loading.value = false
    }
  }

  // Altera o status e reflete o alerta atualizado no detalhe e na lista.
  // Propaga o erro (throw) para a tela tratar o feedback do botão.
  async function changeStatus(id: string, status: AlertStatus) {
    try {
      const updated = await updateAlertStatus(id, status)
      selected.value = updated
      const idx = alerts.value.findIndex((a) => a.id === id)
      if (idx !== -1) alerts.value[idx] = updated
      return updated
    } catch (e) {
      error.value = extractApiError(e)
      throw e
    }
  }

  function clearFilters() {
    filters.status = ''
    filters.severity = ''
  }

  return {
    summary,
    alerts,
    selected,
    loading,
    error,
    filters,
    loadSummary,
    loadAlerts,
    loadAlert,
    changeStatus,
    clearFilters
  }
})

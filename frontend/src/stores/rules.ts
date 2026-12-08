import { defineStore } from 'pinia'
import { ref } from 'vue'
import {
  type DetectionRule,
  type UpdateRuleRequest,
  extractApiError,
  listRules,
  updateRule
} from '../api/rules'

// Store da gestão de regras (Tarefa 12). Mesmo padrão de stores/assets.ts: a escrita
// propaga o erro para a tela tratar o feedback do formulário e também o registra.
export const useRulesStore = defineStore('rules', () => {
  const rules = ref<DetectionRule[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function load() {
    loading.value = true
    error.value = null
    try {
      rules.value = await listRules()
    } catch (e) {
      error.value = extractApiError(e)
    } finally {
      loading.value = false
    }
  }

  async function update(id: string, payload: UpdateRuleRequest) {
    try {
      const updated = await updateRule(id, payload)
      await load()
      return updated
    } catch (e) {
      error.value = extractApiError(e)
      throw e
    }
  }

  return { rules, loading, error, load, update }
})

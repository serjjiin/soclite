import apiClient from './client'
import type { AlertSeverity } from './alerts'

export { extractApiError } from './assets'

// Acesso à API de gestão de regras (/api/rules — Tarefa 12). Name e eventType são
// somente leitura; threshold/janela só valem nas regras com usesThresholdAndWindow.

export interface DetectionRule {
  id: string
  name: string
  description: string
  eventType: string
  severity: AlertSeverity
  threshold: number | null
  timeWindowMinutes: number | null
  enabled: boolean
  usesThresholdAndWindow: boolean
  recommendedPlaybookId: string | null
  recommendedPlaybookTitle: string | null
  createdAt: string
  updatedAt: string | null
}

export interface UpdateRuleRequest {
  description: string
  severity: AlertSeverity
  enabled: boolean
  threshold: number | null
  timeWindowMinutes: number | null
  recommendedPlaybookId: string | null
}

// Mesmos limites do UpdateDetectionRuleRequestValidator no backend.
export const MAX_THRESHOLD = 1000
export const MAX_WINDOW_MINUTES = 1440

export function listRules() {
  return apiClient.get<DetectionRule[]>('/rules').then((r) => r.data)
}

export function updateRule(id: string, payload: UpdateRuleRequest) {
  return apiClient.put<DetectionRule>(`/rules/${id}`, payload).then((r) => r.data)
}

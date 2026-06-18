import apiClient from './client'

// Tipos e funções de acesso às APIs de alertas e dashboard (Tarefa 8/9).
// Reexporta extractApiError de api/assets para tratamento de erro uniforme.
export { extractApiError } from './assets'

export type AlertStatus = 'Open' | 'InAnalysis' | 'Contained' | 'Resolved' | 'FalsePositive'
export type AlertSeverity = 'Low' | 'Medium' | 'High' | 'Critical'

// Conjuntos fechados aceitos pelo backend, na mesma ordem dos enums.
export const ALERT_STATUSES: AlertStatus[] = [
  'Open',
  'InAnalysis',
  'Contained',
  'Resolved',
  'FalsePositive'
]

export const ALERT_SEVERITIES: AlertSeverity[] = ['Low', 'Medium', 'High', 'Critical']

// Rótulos amigáveis para os status (o enum é em inglês no backend).
export const STATUS_LABELS: Record<AlertStatus, string> = {
  Open: 'Aberto',
  InAnalysis: 'Em análise',
  Contained: 'Contido',
  Resolved: 'Resolvido',
  FalsePositive: 'Falso positivo'
}

export interface Alert {
  id: string
  ruleId: string
  ruleName: string
  title: string
  description: string
  severity: AlertSeverity
  status: AlertStatus
  dedupKey: string
  assetId: string | null
  assetName: string | null
  username: string | null
  sourceIp: string | null
  recommendedPlaybookId: string | null
  recommendedPlaybookKey: string | null
  recommendedPlaybookTitle: string | null
  createdAt: string
  closedAt: string | null
}

export interface DashboardSummary {
  totalEvents: number
  totalAlerts: number
  openAlerts: number
  inAnalysisAlerts: number
  containedAlerts: number
  resolvedAlerts: number
  falsePositiveAlerts: number
  criticalAlerts: number
  highAlerts: number
  eventsLast24h: number
  alertsLast24h: number
  alertsBySeverity: Record<string, number>
  alertsByStatus: Record<string, number>
  latestAlerts: Alert[]
}

export interface AlertFilters {
  status?: AlertStatus | ''
  severity?: AlertSeverity | ''
  limit?: number
}

export interface UpdateAlertStatusRequest {
  status: AlertStatus
}

export function getDashboardSummary() {
  return apiClient.get<DashboardSummary>('/dashboard/summary').then((r) => r.data)
}

export function listAlerts(filters: AlertFilters = {}) {
  const params: Record<string, string | number> = {}
  if (filters.status) params.status = filters.status
  if (filters.severity) params.severity = filters.severity
  if (filters.limit) params.limit = filters.limit
  return apiClient.get<Alert[]>('/alerts', { params }).then((r) => r.data)
}

export function getAlert(id: string) {
  return apiClient.get<Alert>(`/alerts/${id}`).then((r) => r.data)
}

export function updateAlertStatus(id: string, status: AlertStatus) {
  return apiClient
    .patch<Alert>(`/alerts/${id}/status`, { status } satisfies UpdateAlertStatusRequest)
    .then((r) => r.data)
}

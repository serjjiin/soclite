import { AxiosError } from 'axios'
import apiClient from './client'

// Tipos e funções de acesso à API de Assets (/api/assets).
// Os enums refletem os conjuntos fechados validados pelo backend (Tarefa 4).

export type AssetType =
  | 'Server'
  | 'Workstation'
  | 'Application'
  | 'Database'
  | 'Firewall'
  | 'Router'
  | 'Other'

export type Criticality = 'Low' | 'Medium' | 'High' | 'Critical'

// Valores para popular os selects do formulário, na mesma ordem do backend.
export const ASSET_TYPES: AssetType[] = [
  'Server',
  'Workstation',
  'Application',
  'Database',
  'Firewall',
  'Router',
  'Other'
]

export const CRITICALITIES: Criticality[] = ['Low', 'Medium', 'High', 'Critical']

export interface Asset {
  id: string
  name: string
  type: AssetType
  ipAddress: string | null
  hostname: string | null
  criticality: Criticality
  owner: string | null
  createdAt: string
}

export interface CreateAssetRequest {
  name: string
  type: AssetType
  ipAddress?: string | null
  hostname?: string | null
  criticality: Criticality
  owner?: string | null
}

export type UpdateAssetRequest = CreateAssetRequest

export function listAssets() {
  return apiClient.get<Asset[]>('/assets').then((r) => r.data)
}

export function getAsset(id: string) {
  return apiClient.get<Asset>(`/assets/${id}`).then((r) => r.data)
}

export function createAsset(payload: CreateAssetRequest) {
  return apiClient.post<Asset>('/assets', payload).then((r) => r.data)
}

export function updateAsset(id: string, payload: UpdateAssetRequest) {
  return apiClient.put<Asset>(`/assets/${id}`, payload).then((r) => r.data)
}

export function deleteAsset(id: string) {
  return apiClient.delete(`/assets/${id}`).then(() => undefined)
}

// Extrai uma mensagem compreensível dos diferentes formatos de erro do backend:
// - 409 Conflict (nome duplicado): { message: "..." }
// - 400 Bad Request (validação): ProblemDetails { errors: { Campo: ["..."] } }
// - demais: mensagem padrão do Axios.
export function extractApiError(error: unknown): string {
  if (error instanceof AxiosError && error.response) {
    const data = error.response.data as
      | { message?: string; errors?: Record<string, string[]>; title?: string }
      | undefined

    if (data?.message) return data.message

    if (data?.errors) {
      const messages = Object.values(data.errors).flat()
      if (messages.length > 0) return messages.join(' ')
    }

    if (data?.title) return data.title

    return `Erro ${error.response.status} ao comunicar com a API.`
  }

  return error instanceof Error ? error.message : 'Erro desconhecido.'
}

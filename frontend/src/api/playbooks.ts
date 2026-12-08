import apiClient from './client'

// Acesso à API de playbooks (Tarefa 8). Usado no detalhe do alerta para mostrar
// os steps do playbook recomendado (o AlertResponse traz só id/key/title) e na
// gestão de regras para escolher o playbook recomendado (Tarefa 12).

export interface Playbook {
  id: string
  key: string
  title: string
  description: string
  steps: string[]
  createdAt: string
}

export function getPlaybook(id: string) {
  return apiClient.get<Playbook>(`/playbooks/${id}`).then((r) => r.data)
}

export function listPlaybooks() {
  return apiClient.get<Playbook[]>('/playbooks').then((r) => r.data)
}

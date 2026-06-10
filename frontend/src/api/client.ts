import axios from 'axios'

// O dev server do Vite faz proxy de /api para o backend (ver vite.config.ts).
const apiClient = axios.create({
  baseURL: '/api'
})

export default apiClient

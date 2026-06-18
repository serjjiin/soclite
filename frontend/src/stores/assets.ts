import { defineStore } from 'pinia'
import { ref } from 'vue'
import {
  type Asset,
  type CreateAssetRequest,
  type UpdateAssetRequest,
  createAsset,
  deleteAsset,
  extractApiError,
  listAssets,
  updateAsset
} from '../api/assets'

// Store de Assets: concentra lista, estados de loading/erro e as operações de
// escrita. Mantém o mesmo padrão Pinia (setup store) já usado em stores/health.ts.
export const useAssetsStore = defineStore('assets', () => {
  const assets = ref<Asset[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function load() {
    loading.value = true
    error.value = null
    try {
      assets.value = await listAssets()
    } catch (e) {
      error.value = extractApiError(e)
    } finally {
      loading.value = false
    }
  }

  // As operações de escrita propagam o erro (throw) para a tela tratar o feedback
  // do formulário (ex.: 409 nome duplicado), mas sempre registram em `error` também.
  async function create(payload: CreateAssetRequest) {
    try {
      const created = await createAsset(payload)
      await load()
      return created
    } catch (e) {
      error.value = extractApiError(e)
      throw e
    }
  }

  async function update(id: string, payload: UpdateAssetRequest) {
    try {
      const updated = await updateAsset(id, payload)
      await load()
      return updated
    } catch (e) {
      error.value = extractApiError(e)
      throw e
    }
  }

  async function remove(id: string) {
    try {
      await deleteAsset(id)
      await load()
    } catch (e) {
      error.value = extractApiError(e)
      throw e
    }
  }

  return { assets, loading, error, load, create, update, remove }
})

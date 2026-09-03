import axios from 'axios'
import { useAuthStore } from '../stores/auth'

/**
 * Single Axios instance for the whole app. Every module's api.ts (e.g.
 * modules/sales/quotations/api.ts) imports this instead of creating its own client, so the
 * Authorization header and base URL are configured in exactly one place.
 */
export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL
})

http.interceptors.request.use((config) => {
  const auth = useAuthStore()
  if (auth.accessToken) {
    config.headers.Authorization = `Bearer ${auth.accessToken}`
  }
  return config
})

/** Standard ApiResponse<T> envelope every backend endpoint returns (ERP.BuildingBlocks.Api). */
export interface ApiResponse<T> {
  success: boolean
  message?: string | null
  data: T
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

import { defineStore } from 'pinia'
import axios from 'axios'
import type { ApiResponse } from '../api/http'

interface AuthenticationResult {
  userId: string
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
}

const STORAGE_KEY = 'erp.auth'

/** Decodes the JWT payload client-side for UI purposes only (permission-aware buttons) - the server
 * is always the actual authority; a hidden/disabled button here is never a security control. */
function decodePermissions(accessToken: string | null): string[] {
  if (!accessToken) return []
  try {
    const payload = accessToken.split('.')[1]
    const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')))
    const claim = json['permission']
    if (!claim) return []
    return Array.isArray(claim) ? claim : [claim]
  } catch {
    return []
  }
}

/**
 * The JWT already carries TenantId/CompanyId/Permissions as claims (issued by
 * ERP.BuildingBlocks.Security.Jwt.JwtTokenService). The frontend still does not manage
 * Tenant/Company itself (the backend enforces those from claims on every request) - it only stores
 * the tokens and attaches the access token to every request (see api/http.ts). Permissions are
 * decoded read-only for UI purposes (hasPermission), closing the "no permission-aware UI" gap noted
 * in this scaffold's original README.
 */
export const useAuthStore = defineStore('auth', {
  state: () => ({
    accessToken: null as string | null,
    refreshToken: null as string | null,
    userId: null as string | null
  }),
  getters: {
    isAuthenticated: (state) => Boolean(state.accessToken),
    permissions: (state) => decodePermissions(state.accessToken)
  },
  actions: {
    hasPermission(code: string): boolean {
      return this.permissions.includes(code)
    },
    restore() {
      const raw = localStorage.getItem(STORAGE_KEY)
      if (!raw) return
      const parsed = JSON.parse(raw) as { accessToken: string; refreshToken: string; userId: string }
      this.accessToken = parsed.accessToken
      this.refreshToken = parsed.refreshToken
      this.userId = parsed.userId
    },
    persist() {
      localStorage.setItem(
        STORAGE_KEY,
        JSON.stringify({ accessToken: this.accessToken, refreshToken: this.refreshToken, userId: this.userId })
      )
    },
    async login(tenantId: string, userName: string, password: string) {
      const response = await axios.post<ApiResponse<AuthenticationResult>>(
        `${import.meta.env.VITE_API_BASE_URL}/api/v1/core/auth/login`,
        { tenantId, userName, password }
      )
      const result = response.data.data
      this.accessToken = result.accessToken
      this.refreshToken = result.refreshToken
      this.userId = result.userId
      this.persist()
    },
    logout() {
      this.accessToken = null
      this.refreshToken = null
      this.userId = null
      localStorage.removeItem(STORAGE_KEY)
    }
  }
})

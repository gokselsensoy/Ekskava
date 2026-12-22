import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { api, setUnauthorizedHandler, tokenStore } from './api'
import type { AuthResponse, CurrentUser } from './types'

interface AuthState {
  user: CurrentUser | null
  loading: boolean
  isManager: boolean
  isOwner: boolean
  login: (login: string, password: string) => Promise<void>
  register: (data: { companyName: string; fullName: string; email: string; password: string }) => Promise<void>
  switchCompany: (companyId: string) => Promise<void>
  logout: () => void
  refresh: () => Promise<void>
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [loading, setLoading] = useState(!!tokenStore.get())
  const qc = useQueryClient()

  const logout = useCallback(() => {
    tokenStore.clear()
    setUser(null)
    qc.clear()
  }, [qc])

  const refresh = useCallback(async () => {
    if (!tokenStore.get()) { setLoading(false); return }
    try {
      setUser(await api.get<CurrentUser>('/auth/me'))
    } catch {
      tokenStore.clear()
      setUser(null)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    setUnauthorizedHandler(logout)
    void refresh()
  }, [logout, refresh])

  const apply = (res: AuthResponse) => {
    tokenStore.set(res.token)
    qc.clear()
    setUser(res.user)
  }

  const value = useMemo<AuthState>(() => ({
    user,
    loading,
    isManager: user?.role === 'Owner' || user?.role === 'Manager',
    isOwner: user?.role === 'Owner',
    login: async (login, password) => apply(await api.post<AuthResponse>('/auth/login', { login, password })),
    register: async (data) => apply(await api.post<AuthResponse>('/auth/register', data)),
    switchCompany: async (companyId) => {
      const res = await api.post<AuthResponse>('/auth/switch-company', { companyId })
      tokenStore.set(res.token)
      // Tam yenileme: açık formlar, önbellek ve canlı bildirim bağlantısı önceki şirkette kalmasın.
      window.location.assign('/')
    },
    logout,
    refresh,
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }), [user, loading, logout, refresh])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth AuthProvider içinde kullanılmalı')
  return ctx
}

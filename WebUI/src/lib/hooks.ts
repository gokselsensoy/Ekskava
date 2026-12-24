import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import * as signalR from '@microsoft/signalr'
import { api, tokenStore } from './api'
import type { Lookups } from './types'
import { toast } from '../components/toast'

/** Form açılır listeleri (makine/şantiye/operatör/müşteri). */
export function useLookups() {
  return useQuery({ queryKey: ['lookups'], queryFn: () => api.get<Lookups>('/company/lookups'), staleTime: 60_000 })
}

/** Kayıt sonrası ilgili listeleri tazelemek için ortak mutation yardımcısı. */
export function useAction<TVars, TRes = unknown>(
  fn: (v: TVars) => Promise<TRes>,
  opts: { success?: string; invalidate?: string[]; onSuccess?: (r: TRes, v: TVars) => void } = {},
) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: (r, v) => {
      if (opts.success) toast.success(opts.success)
      for (const key of opts.invalidate ?? []) void qc.invalidateQueries({ queryKey: [key] })
      opts.onSuccess?.(r, v)
    },
    onError: (e: Error) => toast.error(e.message),
  })
}

/** Gerçek zamanlı bildirimler: yeni uyarı/kayıt gelince listeleri tazeler. */
export function useRealtime(enabled: boolean, isManager: boolean) {
  const qc = useQueryClient()
  useEffect(() => {
    if (!enabled) return
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/notification-hub', { accessTokenFactory: () => tokenStore.get() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build()

    const refreshRecords = () => {
      for (const k of ['worklogs', 'fuel', 'expenses', 'dashboard', 'driver-dashboard', 'alerts', 'settlements', 'payments', 'open-worklogs', 'worklog-payments', 'reports']) void qc.invalidateQueries({ queryKey: [k] })
    }
    conn.on('AlertRaised', (p: { title?: string; message?: string; severity?: string }) => {
      if (isManager) toast.alert(p?.title ?? 'Yeni uyarı', p?.message)
      refreshRecords()
    })
    const names: Record<string, string> = { WorkLog: 'puantaj', FuelEntry: 'yakıt', Expense: 'masraf' }
    conn.on('RecordSubmitted', (p: { recordType?: string; isUpdate?: boolean }) => {
      if (isManager) toast.info(`Yeni ${names[p?.recordType ?? ''] ?? 'kayıt'} ${p?.isUpdate ? 'güncellendi' : 'girildi'}`)
      refreshRecords()
    })
    conn.on('RecordCorrected', (p: { title?: string; message?: string }) => {
      toast.alert(p?.title ?? 'Kaydınız düzeltildi', p?.message)
      refreshRecords()
    })
    // Bir tick ertelenir: React StrictMode'daki mount→unmount→mount döngüsünde boşuna bağlantı açılmaz.
    const timer = setTimeout(() => {
      conn.start().catch(() => { /* bağlantı kurulamazsa uygulama yine çalışır, otomatik yeniden dener */ })
    }, 0)
    return () => { clearTimeout(timer); void conn.stop() }
  }, [enabled, isManager, qc])
}

export function useMediaQuery(q: string) {
  const [m, setM] = useState(() => window.matchMedia(q).matches)
  useEffect(() => {
    const mq = window.matchMedia(q)
    const h = () => setM(mq.matches)
    mq.addEventListener('change', h)
    return () => mq.removeEventListener('change', h)
  }, [q])
  return m
}

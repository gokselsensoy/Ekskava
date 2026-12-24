const TOKEN_KEY = 'ekskava.token'

export const tokenStore = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (t: string) => localStorage.setItem(TOKEN_KEY, t),
  clear: () => localStorage.removeItem(TOKEN_KEY),
}

export class ApiError extends Error {
  status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

let onUnauthorized: (() => void) | null = null
export const setUnauthorizedHandler = (fn: () => void) => { onUnauthorized = fn }

export type Params = Record<string, string | number | boolean | null | undefined>

export function qs(params?: Params) {
  if (!params) return ''
  const s = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v === undefined || v === null || v === '' || v === false) continue
    s.append(k, String(v))
  }
  const str = s.toString()
  return str ? `?${str}` : ''
}

async function request<T>(method: string, path: string, body?: unknown, params?: Params): Promise<T> {
  const headers: Record<string, string> = {}
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  let res: Response
  try {
    res = await fetch(`/api${path}${qs(params)}`, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    })
  } catch {
    throw new ApiError(0, 'Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.')
  }

  if (res.status === 401 && !path.startsWith('/auth/login')) {
    onUnauthorized?.()
    throw new ApiError(401, 'Oturumunuzun süresi doldu, tekrar giriş yapın.')
  }
  const text = await res.text()
  let data: any = undefined
  try { data = text ? JSON.parse(text) : undefined } catch { data = undefined }
  if (!res.ok) {
    const msg = res.status === 429
      ? 'Çok fazla deneme yaptınız, bir dakika sonra tekrar deneyin.'
      : data?.detail || data?.title || 'Bir hata oluştu.'
    throw new ApiError(res.status, msg)
  }
  return data as T
}

/** Raporu indirir (dosya adı sunucudan gelir). */
async function download(path: string, params?: Params) {
  let res: Response
  try {
    res = await fetch(`/api${path}${qs(params)}`, { headers: { Authorization: `Bearer ${tokenStore.get() ?? ''}` } })
  } catch {
    throw new ApiError(0, 'Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.')
  }
  if (res.status === 401) { onUnauthorized?.(); throw new ApiError(401, 'Oturumunuzun süresi doldu, tekrar giriş yapın.') }
  if (!res.ok) throw new ApiError(res.status, ((await res.json().catch(() => null)) as { detail?: string } | null)?.detail ?? 'Dosya hazırlanamadı.')
  const name = /filename="?([^";]+)"?/.exec(res.headers.get('Content-Disposition') ?? '')?.[1] ?? 'rapor.xlsx'
  const url = URL.createObjectURL(await res.blob())
  const a = document.createElement('a')
  a.href = url
  a.download = name
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 60_000)
}

export const api = {
  download,
  get: <T>(path: string, params?: Params) => request<T>('GET', path, undefined, params),
  post: <T = unknown>(path: string, body?: unknown) => request<T>('POST', path, body ?? {}),
  put: <T = unknown>(path: string, body?: unknown) => request<T>('PUT', path, body ?? {}),
  del: <T = unknown>(path: string) => request<T>('DELETE', path),
}

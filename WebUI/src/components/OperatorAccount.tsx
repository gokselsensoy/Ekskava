import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link2 } from 'lucide-react'
import { api } from '../lib/api'
import type { OperatorEmailStatus } from '../lib/types'
import { Field, Input } from './ui'

const TR: Record<string, string> = { ı: 'i', ş: 's', ğ: 'g', ü: 'u', ö: 'o', ç: 'c' }
const suggestUsername = (name: string) => name.toLocaleLowerCase('tr').replace(/[ışğüöç]/g, (c) => TR[c]).trim().replace(/\s+/g, '.').replace(/[^a-z0-9._-]/g, '').slice(0, 30)
const isEmail = (s: string) => /^[^@\s]+@[^@\s]+\.[^@\s.]+$/.test(s)

/** Operatör hesabı formu: e-postanın hesabı yoksa kullanıcı adı + şifre ister, varsa yalnızca bağlar. */
export function useOperatorAccount(fullName: string) {
  const [email, setEmail] = useState('')
  const [username, setUsername] = useState<string | null>(null)
  const [password, setPassword] = useState('')
  const [checked, setChecked] = useState('')
  useEffect(() => {
    const e = email.trim().toLowerCase()
    const t = setTimeout(() => setChecked(isEmail(e) ? e : ''), 500)
    return () => clearTimeout(t)
  }, [email])
  const q = useQuery({
    queryKey: ['operator-email', checked],
    queryFn: () => api.post<{ status: OperatorEmailStatus }>('/users/check-operator-email', { email: checked }),
    enabled: !!checked, gcTime: 0, retry: false,
  })
  const status = checked && checked === email.trim().toLowerCase() ? q.data?.status : undefined
  const name = username ?? suggestUsername(fullName)

  /** Kaydetmeye engel olan sorun; yoksa null. */
  const problem = () => {
    if (!isEmail(email.trim())) return 'Operatör hesabı için geçerli bir e-posta girin'
    if (q.error) return (q.error as Error).message
    if (!status) return 'E-posta kontrol ediliyor, bir saniye sonra tekrar deneyin'
    if (status === 'AlreadyMember') return 'Bu e-posta zaten şirketinizdeki bir operatörde kayıtlı'
    if (status === 'NotAvailable') return 'Bu e-posta bir patron veya yönetici hesabına ait'
    if (status === 'New' && name.trim().length < 3) return 'Kullanıcı adı en az 3 karakter olmalı'
    if (status === 'New' && password.length < 6) return 'Şifre en az 6 karakter olmalı'
    return null
  }
  const body = () => (status === 'Existing' ? { email: checked } : { email: checked, username: name.trim(), password })

  const fields = (
    <div className="space-y-3">
      <Field label="Operatörün e-postası" hint={status ? undefined : 'Hesabı tanımak için kullanılır, e-posta gönderilmez'}
        error={status === 'AlreadyMember' ? 'Bu e-posta zaten şirketinizdeki bir operatörde kayıtlı.' : status === 'NotAvailable' ? 'Bu e-posta bir patron veya yönetici hesabına ait. Başka bir e-posta girin.' : undefined}>
        <Input type="email" autoComplete="off" value={email} onChange={(e) => setEmail(e.target.value)} />
      </Field>
      {status === 'Existing' && (
        <div className="flex gap-2.5 rounded-xl bg-olive-800/5 p-3 text-[13px] text-stone-700">
          <Link2 className="mt-0.5 size-4 flex-none text-brand-600" />
          <span>Bu operatörün zaten bir hesabı var. Kaydedince şirketinize <b>bağlanır</b>; kendi kullanıcı adı ve şifresiyle girmeye devam eder.</span>
        </div>
      )}
      {status === 'New' && (
        <div className="grid gap-3 sm:grid-cols-2">
          <Field label="Kullanıcı adı" hint="Operatör bununla giriş yapar"><Input autoComplete="off" autoCapitalize="none" autoCorrect="off" spellCheck={false} value={name} onChange={(e) => setUsername(e.target.value)} /></Field>
          <Field label="İlk şifre" hint="Operatöre siz iletin"><Input autoComplete="off" value={password} onChange={(e) => setPassword(e.target.value)} placeholder="En az 6 karakter" /></Field>
        </div>
      )}
    </div>
  )
  return { fields, problem, body }
}

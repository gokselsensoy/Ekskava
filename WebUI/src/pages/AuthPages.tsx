import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../lib/auth'
import { Button, Field, Input } from '../components/ui'
import { Logo } from '../components/Logo'

function Shell({ children, title, subtitle }: { children: React.ReactNode; title: string; subtitle: string }) {
  return (
    <div className="bg-olive-panel flex min-h-dvh flex-col items-center justify-center px-4 py-10">
      <div className="mb-7 flex flex-col items-center text-cream">
        <Logo onDark size={56} showName={false} />
        <div className="mt-3 font-display text-3xl font-extrabold tracking-tight">Eks<span className="text-brand-200">kava</span></div>
        <div className="eyebrow mt-1 text-cream/50">Hafriyat ve iş makinesi takip</div>
      </div>
      <div className="w-full max-w-sm rounded-[22px] bg-cream p-6 shadow-2xl">
        <h1 className="text-[22px] font-extrabold">{title}</h1>
        <p className="mb-5 text-sm text-stone-500">{subtitle}</p>
        {children}
      </div>
    </div>
  )
}

export function LoginPage() {
  const { login } = useAuth()
  const nav = useNavigate()
  const [phone, setPhone] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true); setError('')
    try { await login(phone, password); nav('/') } catch (err) { setError((err as Error).message) } finally { setBusy(false) }
  }

  return (
    <Shell title="Giriş yap" subtitle="Telefon numaranız ve şifrenizle girin.">
      <form onSubmit={submit} className="space-y-4">
        <Field label="Telefon"><Input type="tel" inputMode="tel" autoComplete="username" placeholder="05xx xxx xx xx" value={phone} onChange={(e) => setPhone(e.target.value)} required /></Field>
        <Field label="Şifre"><Input type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} required /></Field>
        {error && <div className="rounded-[10px] bg-red-100 px-3.5 py-2.5 text-[13px] text-red-600">{error}</div>}
        <Button type="submit" size="lg" className="w-full" loading={busy}>Giriş</Button>
      </form>
      <p className="mt-5 text-center text-sm text-stone-500">
        Şirketiniz kayıtlı değil mi? <Link to="/register" className="font-semibold text-brand-600">Şirket hesabı oluştur</Link>
      </p>
      <p className="mt-2 text-center text-xs text-stone-400">Operatörler hesaplarını patronlarından alır.</p>
    </Shell>
  )
}

export function RegisterPage() {
  const { register } = useAuth()
  const nav = useNavigate()
  const [f, setF] = useState({ companyName: '', fullName: '', phoneNumber: '', email: '', password: '' })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF((s) => ({ ...s, [k]: e.target.value }))

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true); setError('')
    try { await register({ ...f, email: f.email || undefined }); nav('/') } catch (err) { setError((err as Error).message) } finally { setBusy(false) }
  }

  return (
    <Shell title="Şirket hesabı oluştur" subtitle="Patron hesabı açılır; operatörleri sonra eklersiniz.">
      <form onSubmit={submit} className="space-y-3">
        <Field label="Şirket adı"><Input value={f.companyName} onChange={set('companyName')} required /></Field>
        <Field label="Adınız soyadınız"><Input value={f.fullName} onChange={set('fullName')} required /></Field>
        <Field label="Telefon (giriş için)"><Input type="tel" inputMode="tel" value={f.phoneNumber} onChange={set('phoneNumber')} placeholder="05xx xxx xx xx" required /></Field>
        <Field label="E-posta (isteğe bağlı)"><Input type="email" value={f.email} onChange={set('email')} /></Field>
        <Field label="Şifre" hint="En az 6 karakter"><Input type="password" autoComplete="new-password" value={f.password} onChange={set('password')} required /></Field>
        {error && <div className="rounded-[10px] bg-red-100 px-3.5 py-2.5 text-[13px] text-red-600">{error}</div>}
        <Button type="submit" size="lg" className="w-full" loading={busy}>Hesap oluştur</Button>
      </form>
      <p className="mt-5 text-center text-sm text-stone-500">Hesabınız var mı? <Link to="/login" className="font-semibold text-brand-600">Giriş yap</Link></p>
    </Shell>
  )
}

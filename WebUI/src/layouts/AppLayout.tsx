import { useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  Bell, Building2, Check, ChevronsUpDown, ClipboardList, Fuel, Gauge, HardHat, Home, Landmark, LogOut, Menu, Receipt, Settings, ShieldAlert,
  Truck, UserCog, Users, Wallet, HandCoins, BarChart3, MapPin, type LucideIcon,
} from 'lucide-react'
import { useAuth } from '../lib/auth'
import { useAction, useRealtime } from '../lib/hooks'
import { api } from '../lib/api'
import { L } from '../lib/format'
import { cx, Sheet } from '../components/ui'
import { Logo } from '../components/Logo'
import type { Dashboard } from '../lib/types'

interface NavItem { to: string; label: string; icon: LucideIcon; owner?: boolean; section?: string }

const managerNav: NavItem[] = [
  { to: '/', label: 'Panel', icon: Gauge, section: 'Genel' },
  { to: '/alerts', label: 'Uyarılar', icon: Bell, section: 'Genel' },
  { to: '/worklogs', label: 'Puantaj', icon: ClipboardList, section: 'Kayıtlar' },
  { to: '/fuel', label: 'Yakıt', icon: Fuel, section: 'Kayıtlar' },
  { to: '/expenses', label: 'Masraflar', icon: Receipt, section: 'Kayıtlar' },
  { to: '/settlements', label: 'Hesap kapatma', icon: HandCoins, section: 'Ödeme' },
  { to: '/payments', label: 'Avans ve ödemeler', icon: Wallet, section: 'Ödeme' },
  { to: '/customer-payments', label: 'Müşteri ödemeleri', icon: Landmark, section: 'Ödeme' },
  { to: '/reports', label: 'Raporlar', icon: BarChart3, section: 'Analiz' },
  { to: '/drivers', label: 'Operatörler', icon: HardHat, section: 'Tanımlar' },
  { to: '/machines', label: 'Makineler', icon: Truck, section: 'Tanımlar' },
  { to: '/sites', label: 'Şantiye & müşteri', icon: MapPin, section: 'Tanımlar' },
  { to: '/alert-rules', label: 'Uyarı kuralları', icon: ShieldAlert, section: 'Yönetim' },
  { to: '/users', label: 'Kullanıcılar', icon: Users, section: 'Yönetim' },
  { to: '/settings', label: 'Şirket ayarları', icon: Settings, owner: true, section: 'Yönetim' },
]
const managerBottom = ['/', '/worklogs', '/fuel', '/alerts']

const driverNav: NavItem[] = [
  { to: '/', label: 'Bugün', icon: Home, section: 'Genel' },
  { to: '/worklogs', label: 'Puantajım', icon: ClipboardList, section: 'Kayıtlarım' },
  { to: '/fuel', label: 'Yakıt', icon: Fuel, section: 'Kayıtlarım' },
  { to: '/expenses', label: 'Masraf', icon: Receipt, section: 'Kayıtlarım' },
  { to: '/account', label: 'Hesabım', icon: UserCog, section: 'Hesap' },
]

export function AppLayout() {
  const { user, isManager, isOwner, logout } = useAuth()
  const [menuOpen, setMenuOpen] = useState(false)
  const [companyOpen, setCompanyOpen] = useState(false)
  const multi = (user?.companies.length ?? 0) > 1
  const location = useLocation()
  useRealtime(!!user, isManager)

  // Uyarı rozeti için açık uyarı sayısı (panel verisinden)
  const dash = useQuery({ queryKey: ['dashboard'], queryFn: () => api.get<Dashboard>('/dashboard'), enabled: isManager, staleTime: 30_000 })
  const openAlerts = dash.data?.openAlerts ?? 0
  const pending: Record<string, number> = { '/worklogs': dash.data?.pendingWorkLogs ?? 0, '/fuel': dash.data?.pendingFuelEntries ?? 0, '/expenses': dash.data?.pendingExpenses ?? 0 }

  const nav = (isManager ? managerNav : driverNav).filter((n) => !n.owner || isOwner)
  const bottom = isManager ? managerBottom.map((to) => nav.find((n) => n.to === to)!).filter(Boolean) : nav
  const isActive = (to: string) => (to === '/' ? location.pathname === '/' : location.pathname.startsWith(to))

  /** Açık uyarı kırmızı, onay bekleyen kayıt sarı sayıyla gösterilir. */
  const badge = (to: string, className = 'ml-auto px-1.5 text-[11px]') => {
    const count = to === '/alerts' ? openAlerts : pending[to] ?? 0
    return count > 0 ? <span title={to === '/alerts' ? 'Açık uyarı' : 'Onay bekleyen'} className={cx('rounded-full font-bold', to === '/alerts' ? 'bg-red-600 text-white' : 'bg-gold text-stone-900', className)}>{count}</span> : null
  }
  const sections = [...new Set(nav.map((n) => n.section ?? ''))]
  const initials = (user?.fullName ?? '').split(' ').filter(Boolean).slice(0, 2).map((w) => w[0]).join('').toLocaleUpperCase('tr')
  const hour = new Date().getHours()
  const greeting = hour < 6 ? 'İyi geceler' : hour < 12 ? 'Günaydın' : hour < 18 ? 'İyi günler' : 'İyi akşamlar'
  const firstName = user?.fullName?.split(' ')[0]

  return (
    <div className="min-h-dvh lg:pl-[248px]">
      {/* Masaüstü yan menü */}
      <aside className="print:hidden bg-olive-panel fixed inset-y-0 left-0 z-30 hidden w-[248px] flex-col px-3.5 py-5 text-cream lg:flex">
        <div className="px-1.5 pb-5">
          <Logo onDark />
          {multi
            ? <button onClick={() => setCompanyOpen(true)} className="mt-2.5 flex w-full items-center gap-2 rounded-xl bg-cream/10 px-3 py-2 text-left text-[13px] font-semibold hover:bg-cream/15"><span className="min-w-0 flex-1 truncate">{user?.companyName}</span><ChevronsUpDown className="size-4 flex-none text-cream/60" /></button>
            : <div className="mt-1.5 truncate pl-0.5 text-xs text-cream/50">{user?.companyName}</div>}
        </div>
        <nav className="flex-1 space-y-[18px] overflow-y-auto [scrollbar-color:rgba(255,255,255,.18)_transparent] [scrollbar-width:thin]">
          {sections.map((sec) => (
            <div key={sec} className="grid gap-0.5">
              <span className="px-3 pb-1.5 text-[10.5px] font-bold uppercase tracking-[0.14em] text-cream/40">{sec}</span>
              {nav.filter((n) => (n.section ?? '') === sec).map((n) => (
                <NavLink key={n.to} to={n.to} end={n.to === '/'}
                  className={({ isActive }) => cx('relative flex h-[42px] items-center gap-3 rounded-xl px-3 text-sm font-medium transition',
                    isActive ? 'bg-brand-400/15 text-brand-200 before:absolute before:-left-3.5 before:inset-y-2.5 before:w-[3px] before:rounded-r before:bg-gold' : 'text-cream/75 hover:bg-cream/5 hover:text-cream')}>
                  <n.icon className="size-[18px]" />{n.label}{badge(n.to)}
                </NavLink>
              ))}
            </div>
          ))}
        </nav>
        <div className="grid gap-1.5 border-t border-cream/10 pt-3.5">
          <NavLink to="/account" className="flex min-w-0 items-center gap-2.5 rounded-xl px-1.5 py-1.5 hover:bg-cream/5">
            <span className="bg-gold grid size-[38px] flex-none place-items-center rounded-full text-[13px] font-bold text-stone-900">{initials}</span>
            <span className="grid min-w-0">
              <strong className="truncate text-[13.5px]">{user?.fullName}</strong>
              <small className="text-xs text-cream/50">{L.role[user?.role ?? '']}</small>
            </span>
          </NavLink>
          <button onClick={logout} className="flex h-[42px] items-center gap-3 rounded-xl px-3 text-sm font-medium text-cream/75 transition hover:bg-cream/5 hover:text-red-200"><LogOut className="size-[18px]" /> Çıkış yap</button>
        </div>
      </aside>

      {/* Mobil üst çubuk */}
      <header className="print:hidden bg-olive-panel sticky top-0 z-20 flex items-center justify-between px-4 py-3 text-cream lg:hidden" style={{ paddingTop: 'max(0.75rem, env(safe-area-inset-top))' }}>
        <div className="min-w-0">
          <Logo onDark size={30} />
          {multi
            ? <button onClick={() => setCompanyOpen(true)} className="mt-1 flex max-w-60 items-center gap-1.5 rounded-lg bg-cream/10 px-2.5 py-1.5 text-[13px] font-semibold"><span className="truncate">{user?.companyName}</span><ChevronsUpDown className="size-3.5 flex-none text-cream/60" /></button>
            : <div className="max-w-56 truncate pl-0.5 text-xs text-cream/50">{user?.companyName}</div>}
        </div>
        <button onClick={() => setMenuOpen(true)} className="bg-gold grid size-10 place-items-center rounded-full text-[13px] font-bold text-stone-900" aria-label="Menü">{initials || <Menu className="size-5" />}</button>
      </header>

      <main className="mx-auto max-w-6xl px-4 pb-28 pt-4 sm:px-6 lg:px-9 lg:pb-10 lg:pt-7">
        <div className="mb-1 print:hidden text-[13px] text-stone-500">{greeting}{firstName ? `, ${firstName}` : ''}</div>
        {user?.mustChangePassword && location.pathname !== '/account' && (
          <NavLink to="/account" className="print:hidden mb-4 block rounded-[14px] bg-amber-100 p-3 text-sm text-amber-700">
            Şifreniz yönetici tarafından belirlendi. Güvenliğiniz için <b>şifrenizi değiştirin</b> →
          </NavLink>
        )}
        <Outlet />
      </main>

      {/* Mobil alt menü */}
      <nav className="print:hidden pb-safe fixed inset-x-0 bottom-0 z-30 border-t border-stone-200 bg-white/95 backdrop-blur lg:hidden">
        <div className="grid" style={{ gridTemplateColumns: `repeat(${bottom.length + (isManager ? 1 : 0)}, minmax(0, 1fr))` }}>
          {bottom.map((n) => (
            <NavLink key={n.to} to={n.to} end={n.to === '/'}
              className={cx('relative flex flex-col items-center gap-0.5 py-2 text-[11px]', isActive(n.to) ? 'font-bold text-stone-900' : 'font-medium text-stone-500')}>
              <span className={cx('grid h-7 w-12 place-items-center rounded-full transition', isActive(n.to) && 'bg-gold')}><n.icon className="size-5" /></span>
              {n.label}
              {badge(n.to, 'absolute right-[18%] top-1 px-1 text-[10px] ring-2 ring-white')}
            </NavLink>
          ))}
          {isManager && (
            <button onClick={() => setMenuOpen(true)} className="flex flex-col items-center gap-0.5 py-2 text-[11px] font-medium text-stone-500"><span className="grid h-7 w-12 place-items-center"><Menu className="size-5" /></span>Diğer</button>
          )}
        </div>
      </nav>

      <CompanySheet open={companyOpen} onClose={() => setCompanyOpen(false)} />
      <Sheet open={menuOpen} onClose={() => setMenuOpen(false)} title={user?.fullName ?? 'Menü'}>
        {sections.map((sec) => (
          <div key={sec} className="mb-4">
            <div className="eyebrow mb-2 text-brand-600">{sec}</div>
            <div className="grid grid-cols-3 gap-2">
              {nav.filter((n) => (n.section ?? '') === sec).map((n) => (
                <NavLink key={n.to} to={n.to} end={n.to === '/'} onClick={() => setMenuOpen(false)}
                  className={({ isActive }) => cx('relative flex flex-col items-center gap-1.5 rounded-[14px] border p-3 text-center text-xs font-semibold', isActive ? 'border-olive-800 bg-olive-800 text-brand-200' : 'border-stone-200 bg-white')}>
                  <span className="grid size-10 place-items-center rounded-full bg-cream"><n.icon className="size-5 text-stone-800" /></span>{n.label}
                  {badge(n.to, 'absolute right-2 top-2 px-1.5 text-[10px]')}
                </NavLink>
              ))}
              {isManager && sec === sections[sections.length - 1] && (
                <NavLink to="/account" onClick={() => setMenuOpen(false)} className="flex flex-col items-center gap-1.5 rounded-[14px] border border-stone-200 bg-white p-3 text-xs font-semibold"><span className="grid size-10 place-items-center rounded-full bg-cream"><UserCog className="size-5" /></span>Hesabım</NavLink>
              )}
            </div>
          </div>
        ))}
        <button onClick={logout} className="mt-2 flex w-full items-center justify-center gap-2 rounded-full border border-stone-300 bg-white py-3 font-semibold text-red-600"><LogOut className="size-4" /> Çıkış yap</button>
        <div className="mt-3 flex items-center justify-center gap-1 text-xs text-stone-500"><Building2 className="size-3" />{user?.companyName}</div>
      </Sheet>
    </div>
  )
}

/** Birden fazla patronla çalışan operatör: hangi şirkete kayıt gireceğini buradan seçer. */
function CompanySheet({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { user, switchCompany } = useAuth()
  const go = useAction((id: string) => switchCompany(id))
  return (
    <Sheet open={open} onClose={onClose} title="Şirket seç" description="Girdiğiniz kayıtlar seçili şirkete eklenir.">
      <div className="space-y-2">
        {user?.companies.map((c) => {
          const current = c.id === user.companyId
          return (
            <button key={c.id} disabled={go.isPending} onClick={() => (current ? onClose() : go.mutate(c.id))}
              className={cx('flex w-full items-center gap-3 rounded-[14px] border p-3.5 text-left font-semibold', current ? 'border-brand-400 bg-brand-400/10' : 'border-stone-200 bg-white')}>
              <Building2 className="size-5 flex-none text-stone-500" /><span className="min-w-0 flex-1 truncate">{c.name}</span>{current && <Check className="size-5 flex-none text-brand-600" />}
            </button>
          )
        })}
      </div>
    </Sheet>
  )
}

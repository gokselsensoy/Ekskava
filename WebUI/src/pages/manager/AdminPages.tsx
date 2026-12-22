import { useEffect, useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { AlertTriangle, Check, KeyRound, Pencil, Plus, Trash2, X } from 'lucide-react'
import { api } from '../../lib/api'
import { useAuth } from '../../lib/auth'
import { useAction, useLookups } from '../../lib/hooks'
import { dateTimeTr, dateTr, L, label, num, numStr, options, parseNum, presetRange, tl, todayIso } from '../../lib/format'
import type { Alert, AlertRule, CompanySettings, DriverPayment, DriverPaymentSummary, Paged, PagedWithSummary, UserItem } from '../../lib/types'
import { Badge, Button, Card, confirmAction, cx, Empty, ErrorBox, Field, Input, NumInput, PageHeader, Pager, RangePicker, Select, Sheet, Spinner, Stat, Table, Tabs, Textarea, Toggle } from '../../components/ui'
import { useOperatorAccount } from '../../components/OperatorAccount'
import { toast } from '../../components/toast'

/* ============================ ÖDEMELER ============================ */
export function PaymentsPage() {
  const [sp] = useSearchParams()
  const { data: lk } = useLookups()
  const [range, setRange] = useState(presetRange('month'))
  const [driverId, setDriverId] = useState(sp.get('driverId') ?? '')
  const [type, setType] = useState('')
  const [page, setPage] = useState(1)
  const [form, setForm] = useState<{ p?: DriverPayment } | null>(null)
  const q = useQuery({
    queryKey: ['payments', range, driverId, type, page],
    queryFn: () => api.get<PagedWithSummary<DriverPayment, DriverPaymentSummary>>('/driverpayments', { startDate: range.from, endDate: range.to, driverId, type, pageNumber: page, pageSize: 50 }),
    placeholderData: keepPreviousData,
  })
  const s = q.data?.summary
  return (
    <div>
      <PageHeader title="Avans ve ödemeler" subtitle="Avans, prim ve kesintiler; dönem ödemeleri Hesap kapatma sayfasından yapılır"
        actions={<Button onClick={() => setForm({})}><Plus className="size-4" /> Ödeme ekle</Button>} />
      <div className="mb-4 space-y-2">
        <RangePicker value={range} onChange={(r) => { setRange(r); setPage(1) }} />
        <div className="flex flex-wrap gap-2">
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={driverId} onChange={(e) => { setDriverId(e.target.value); setPage(1) }} placeholder="Tüm operatörler" options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} />
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={type} onChange={(e) => { setType(e.target.value); setPage(1) }} placeholder="Tüm türler" options={options(L.driverPaymentType)} />
        </div>
      </div>
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-5">
          <Stat label="Avans" value={tl(s.totalAdvance)} />
          <Stat label="Maaş/hakediş" value={tl(s.totalSalary)} />
          <Stat label="Masraf iadesi" value={tl(s.totalReimbursement)} />
          <Stat label="Prim" value={tl(s.totalBonus)} />
          <Stat label="Kesinti" value={tl(s.totalDeduction)} />
        </div>
      )}
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !q.data!.page.items.length ? <Empty text="Bu aralıkta ödeme yok." /> : (
        <div className="space-y-2">
          {q.data!.page.items.map((p) => (
            <Card key={p.id} onClick={() => (p.settlementId ? toast.info(p.isSettlementEntry ? 'Bu satır hesap kapatmadan geldi. Değiştirmek için Hesap kapatma sayfasından ödemeyi geri alın.' : 'Bu kayıt bir hesap kapatmada düşüldü. Değiştirmek için önce o ödemeyi geri alın.') : setForm({ p }))} className="flex items-center justify-between gap-3 p-3">
              <div className="min-w-0">
                <div className="font-semibold">{p.driverName}</div>
                <div className="truncate text-sm text-stone-500">{dateTr(p.date)} · {label(L.driverPaymentType, p.type)} · {label(L.paymentMethod, p.method)}{p.description ? ` · ${p.description}` : ''}</div>
                {p.settlementId && !p.isSettlementEntry && <div className="mt-1"><Badge tone="green">Hesaptan düşüldü</Badge></div>}
              </div>
              <div className={cx('tabular font-bold', p.type === 'Deduction' && 'text-red-600')}>{p.type === 'Deduction' ? '−' : ''}{tl(p.amount)}</div>
            </Card>
          ))}
          <Pager page={page} totalPages={q.data!.page.totalPages} total={q.data!.page.totalCount} onChange={setPage} />
        </div>
      )}
      {form && <PaymentForm p={form.p} defaultDriverId={driverId} onClose={() => setForm(null)} />}
    </div>
  )
}

function PaymentForm({ p, defaultDriverId, onClose }: { p?: DriverPayment; defaultDriverId?: string; onClose: () => void }) {
  const { data: lk } = useLookups()
  const [f, setF] = useState({ driverId: p?.driverId ?? defaultDriverId ?? '', date: p?.date ?? todayIso(), type: p?.type ?? 'Advance', amount: numStr(p?.amount), method: p?.method ?? 'Cash', description: p?.description ?? '' })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const inv = ['payments', 'reports', 'driver-dashboard', 'settlements']
  const save = useAction(() => {
    const body = { ...f, amount: parseNum(f.amount), description: f.description || null }
    return p ? api.put(`/driverpayments/${p.id}`, body) : api.post('/driverpayments', body)
  }, { success: 'Ödeme kaydedildi', invalidate: inv, onSuccess: onClose })
  const del = useAction(() => api.del(`/driverpayments/${p!.id}`), { success: 'Silindi', invalidate: inv, onSuccess: onClose })
  const submit = () => {
    if (!f.driverId) return toast.error('Operatör seçin')
    if (!parseNum(f.amount)) return toast.error('Tutar girin')
    save.mutate(undefined)
  }
  return (
    <Sheet open onClose={onClose} title={p ? 'Ödemeyi düzenle' : 'Ödeme ekle'} description="Avans, maaş, prim ya da masraf iadesi gibi operatöre yapılan ödemeleri girin. Hakedişten düşülür."
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>
        {p && <Button variant="ghost" className="text-red-600" onClick={() => confirmAction('Ödeme silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Operatör *" className="col-span-2"><Select value={f.driverId} onChange={set('driverId')} placeholder="Seçin" options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} /></Field>
        <Field label="Tarih"><Input type="date" value={f.date} onChange={set('date')} /></Field>
        <Field label="Tür"><Select value={f.type} onChange={set('type')} options={options(L.driverPaymentType)} /></Field>
        <Field label="Tutar (TL) *"><NumInput value={f.amount} onChange={set('amount')} className="text-lg" /></Field>
        <Field label="Yöntem"><Select value={f.method} onChange={set('method')} options={options({ Cash: 'Nakit', BankTransfer: 'Havale/EFT', CompanyCard: 'Şirket kartı' })} /></Field>
        <Field label="Açıklama" className="col-span-2"><Textarea value={f.description} onChange={set('description')} /></Field>
      </div>
      <p className="mt-3 text-xs text-stone-500">Prim operatörün alacağını artırır; avans, maaş ödemesi, masraf iadesi ve kesinti azaltır.</p>
    </Sheet>
  )
}

/* ============================ UYARILAR ============================ */
export function AlertsPage() {
  const nav = useNavigate()
  const [status, setStatus] = useState('Open')
  const [page, setPage] = useState(1)
  const [sel, setSel] = useState<Set<string>>(new Set())
  const [closing, setClosing] = useState<{ ids: string[]; status: 'Resolved' | 'Dismissed' } | null>(null)
  const q = useQuery({
    queryKey: ['alerts', status, page],
    queryFn: () => api.get<Paged<Alert>>('/alerts', { status, pageNumber: page, pageSize: 50 }),
    placeholderData: keepPreviousData,
  })
  const toggle = (id: string) => setSel((s) => { const n = new Set(s); if (n.has(id)) n.delete(id); else n.add(id); return n })
  const goRecord = (a: Alert) => {
    const path = a.recordType === 'WorkLog' ? '/worklogs' : a.recordType === 'FuelEntry' ? '/fuel' : a.recordType === 'Expense' ? '/expenses' : a.machineId ? '/machines' : null
    if (path) nav(path + (a.driverId && a.recordType ? `?driverId=${a.driverId}&alerts=1` : ''))
  }
  return (
    <div>
      <PageHeader title="Uyarılar" subtitle="Kurallara takılan kayıtlar, bakım zamanı, sayaç geri gitmesi, belge süreleri" />
      <Tabs value={status} onChange={(v) => { setStatus(v); setPage(1); setSel(new Set()) }} items={[{ value: 'Open', label: 'Açık' }, { value: 'Resolved', label: 'Çözülen' }, { value: 'Dismissed', label: 'Yok sayılan' }]} />
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !q.data!.items.length ? <Empty text={status === 'Open' ? 'Açık uyarı yok 👍' : 'Kayıt yok.'} /> : (
        <div className="space-y-2">
          {q.data!.items.map((a) => (
            <Card key={a.id} className="p-3">
              <div className="flex items-start gap-3">
                {status === 'Open' && <input type="checkbox" className="mt-1 size-5 accent-olive-800" checked={sel.has(a.id)} onChange={() => toggle(a.id)} />}
                <AlertTriangle className={cx('mt-0.5 size-5 shrink-0', a.severity === 'Critical' ? 'text-red-600' : a.severity === 'Warning' ? 'text-amber-500' : 'text-brand-600')} />
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-semibold">{a.title}</span>
                    <Badge tone={a.severity === 'Critical' ? 'red' : a.severity === 'Warning' ? 'amber' : 'blue'}>{label(L.severity, a.severity)}</Badge>
                    <Badge>{label(L.alertSource, a.source)}</Badge>
                  </div>
                  <div className="text-sm text-stone-700">{a.message}</div>
                  <div className="text-xs text-stone-400">{dateTimeTr(a.createdAt)}{a.resolvedByName ? ` · ${a.resolvedByName} (${dateTimeTr(a.resolvedAt)})` : ''}{a.resolutionNote ? ` · “${a.resolutionNote}”` : ''}</div>
                  <div className="mt-2 flex flex-wrap gap-2">
                    {(a.recordType || a.machineId) && <Button size="sm" variant="secondary" onClick={() => goRecord(a)}>Kayda git</Button>}
                    {status === 'Open' && <>
                      <Button size="sm" variant="success" onClick={() => setClosing({ ids: [a.id], status: 'Resolved' })}><Check className="size-4" /> Çözüldü</Button>
                      <Button size="sm" variant="ghost" onClick={() => setClosing({ ids: [a.id], status: 'Dismissed' })}><X className="size-4" /> Yok say</Button>
                    </>}
                  </div>
                </div>
              </div>
            </Card>
          ))}
          <Pager page={page} totalPages={q.data!.totalPages} total={q.data!.totalCount} onChange={setPage} />
        </div>
      )}
      {sel.size > 0 && (
        <div className="fixed inset-x-0 bottom-20 z-30 flex justify-center px-3 lg:bottom-6">
          <div className="flex items-center gap-2 rounded-full bg-olive-900 px-4 py-2 text-cream shadow-xl ring-1 ring-brand-400/30">
            <span className="text-sm">{sel.size} seçildi</span>
            <Button size="sm" variant="success" onClick={() => setClosing({ ids: [...sel], status: 'Resolved' })}>Çözüldü</Button>
            <Button size="sm" variant="secondary" onClick={() => setClosing({ ids: [...sel], status: 'Dismissed' })}>Yok say</Button>
          </div>
        </div>
      )}
      {closing && <CloseAlertSheet {...closing} onClose={() => { setClosing(null); setSel(new Set()) }} />}
    </div>
  )
}

function CloseAlertSheet({ ids, status, onClose }: { ids: string[]; status: 'Resolved' | 'Dismissed'; onClose: () => void }) {
  const [note, setNote] = useState('')
  const save = useAction(() => api.post('/alerts/close', { ids, status, note: note || null }), { success: 'Uyarı kapatıldı', invalidate: ['alerts', 'dashboard', 'worklogs', 'fuel', 'expenses'], onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={status === 'Resolved' ? 'Çözüldü olarak işaretle' : 'Yok say'} description="Seçilen uyarılar kapatılır. İsterseniz neden kapattığınızı not edin."
      footer={<Button className="w-full" loading={save.isPending} onClick={() => save.mutate(undefined)}>Onayla ({ids.length})</Button>}>
      <Field label="Not (isteğe bağlı)"><Textarea value={note} onChange={(e) => setNote(e.target.value)} placeholder="Örn: Operatörle görüşüldü, kayıt düzeltildi" /></Field>
    </Sheet>
  )
}

/* ============================ UYARI KURALLARI ============================ */
export function AlertRulesPage() {
  const q = useQuery({ queryKey: ['alertrules'], queryFn: () => api.get<AlertRule[]>('/alertrules') })
  const [form, setForm] = useState<{ r?: AlertRule } | null>(null)
  return (
    <div>
      <PageHeader title="Uyarı kuralları" subtitle="Bir kayıt bu kurallara takılınca size anında bildirim gelir"
        actions={<Button onClick={() => setForm({})}><Plus className="size-4" /> Kural ekle</Button>} />
      {q.isLoading ? <Spinner /> : !q.data?.length ? (
        <Empty text="Henüz kural yok. Örn: “Yakıt tutarı 3.000 TL'den büyükse” veya “Günlük çalışma 10 saatten büyükse”." action={<Button onClick={() => setForm({})}>Kural ekle</Button>} />
      ) : (
        <div className="grid gap-2 sm:grid-cols-2">
          {q.data.map((r) => (
            <Card key={r.id} onClick={() => setForm({ r })} className="p-3">
              <div className="flex items-start justify-between gap-2">
                <div className="font-semibold">{r.name}</div>
                <div className="flex gap-1">
                  {!r.isActive && <Badge>Pasif</Badge>}
                  <Badge tone={r.severity === 'Critical' ? 'red' : r.severity === 'Warning' ? 'amber' : 'blue'}>{label(L.severity, r.severity)}</Badge>
                </div>
              </div>
              <div className="mt-1 text-sm text-stone-600">
                {label(L.alertMetric, r.metric)} <b>{num(r.threshold)} {L.alertMetricUnit[r.metric]}</b> {label(L.operator, r.operator)} uyar
                {r.machineType ? ` (yalnızca ${label(L.machineType, r.machineType)})` : ''}
              </div>
              {r.openAlertCount > 0 && <div className="mt-1 text-xs text-red-600">{r.openAlertCount} açık uyarı</div>}
            </Card>
          ))}
        </div>
      )}
      {form && <RuleForm r={form.r} onClose={() => setForm(null)} />}
    </div>
  )
}

function RuleForm({ r, onClose }: { r?: AlertRule; onClose: () => void }) {
  const [f, setF] = useState({
    name: r?.name ?? '', metric: r?.metric ?? 'FuelAmount', operator: r?.operator ?? 'GreaterThan', threshold: numStr(r?.threshold),
    severity: r?.severity ?? 'Warning', machineType: r?.machineType ?? '', isActive: r?.isActive ?? true,
  })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const save = useAction(() => {
    const body = { ...f, threshold: parseNum(f.threshold), machineType: f.machineType || null, name: f.name || `${L.alertMetric[f.metric]} ${L.operator[f.operator]}` }
    return r ? api.put(`/alertrules/${r.id}`, body) : api.post('/alertrules', body)
  }, { success: 'Kural kaydedildi', invalidate: ['alertrules'], onSuccess: onClose })
  const del = useAction(() => api.del(`/alertrules/${r!.id}`), { success: 'Kural silindi', invalidate: ['alertrules'], onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={r ? 'Kuralı düzenle' : 'Kural ekle'} description="Bir kayıt bu koşula uyduğunda size anında uyarı gelir. Örn: yakıt tutarı 3.000 TL'den büyükse."
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" loading={save.isPending} disabled={parseNum(f.threshold) === null} onClick={() => save.mutate(undefined)}>Kaydet</Button>
        {r && <Button variant="ghost" className="text-red-600" onClick={() => confirmAction('Kural silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="space-y-3">
        <Field label="Ne kontrol edilsin?"><Select value={f.metric} onChange={set('metric')} options={options(L.alertMetric)} /></Field>
        <div className="grid grid-cols-2 gap-3">
          <Field label="Koşul"><Select value={f.operator} onChange={set('operator')} options={options({ GreaterThan: 'Büyükse', LessThan: 'Küçükse' })} /></Field>
          <Field label={`Eşik (${L.alertMetricUnit[f.metric]})`}><NumInput value={f.threshold} onChange={set('threshold')} /></Field>
          <Field label="Önem"><Select value={f.severity} onChange={set('severity')} options={options(L.severity)} /></Field>
          <Field label="Makine türü"><Select value={f.machineType} onChange={set('machineType')} placeholder="Hepsi" options={options(L.machineType)} /></Field>
        </div>
        <Field label="Kural adı"><Input value={f.name} onChange={set('name')} placeholder="Örn: Pahalı yakıt alımı" /></Field>
        <Toggle checked={f.isActive} onChange={(v) => setF({ ...f, isActive: v })} label="Aktif" />
        <div className="rounded-xl bg-stone-100 p-3 text-sm">
          Özet: <b>{L.alertMetric[f.metric]}</b> {f.threshold || '…'} {L.alertMetricUnit[f.metric]} değerinden {f.operator === 'GreaterThan' ? 'büyükse' : 'küçükse'} uyar.
        </div>
      </div>
    </Sheet>
  )
}

/* ============================ KULLANICILAR ============================ */
export function UsersPage() {
  const { isOwner } = useAuth()
  const q = useQuery({ queryKey: ['users'], queryFn: () => api.get<UserItem[]>('/users') })
  const [form, setForm] = useState<{ u?: UserItem } | null>(null)
  const [reset, setReset] = useState<UserItem | null>(null)
  return (
    <div>
      <PageHeader title="Kullanıcılar" subtitle="Sisteme giriş yapabilen kişiler (yönetici ve operatör hesapları)"
        actions={<Button onClick={() => setForm({})}><Plus className="size-4" /> Kullanıcı ekle</Button>} />
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : (
        <Table head={['Ad', 'Giriş bilgisi', 'Rol', 'Durum', 'Son giriş', '']}>
          {q.data!.map((u) => (
            <tr key={u.id}>
              <td className="font-medium">{u.fullName}</td><td>{u.username ? <><div className="font-medium">{u.username}</div><div className="text-xs text-stone-500">{u.email}</div></> : u.email}</td><td>{L.role[u.role]}{u.isShared && <> <Badge tone="blue">Ortak hesap</Badge></>}</td>
              <td>{u.isActive ? <Badge tone="green">Aktif</Badge> : <Badge tone="red">Pasif</Badge>}</td>
              <td>{u.lastLoginAt ? dateTimeTr(u.lastLoginAt) : '—'}</td>
              <td className="flex gap-1">
                {(isOwner || u.role !== 'Owner') && <>
                  <Button size="sm" variant="ghost" onClick={() => setForm({ u })}><Pencil className="size-4" /></Button>
                  {!u.isShared && <Button size="sm" variant="ghost" onClick={() => setReset(u)} title="Şifre sıfırla"><KeyRound className="size-4" /></Button>}
                </>}
              </td>
            </tr>
          ))}
        </Table>
      )}
      <p className="mt-2 text-xs text-stone-500">Patron ve yöneticiler e-posta, operatörler kullanıcı adıyla girer. “Ortak hesap” başka bir şirkete de bağlıdır; şifresini yalnızca kendisi değiştirebilir.</p>
      {form && <UserForm u={form.u} onClose={() => setForm(null)} />}
      {reset && <ResetPassword u={reset} onClose={() => setReset(null)} />}
    </div>
  )
}

function UserForm({ u, onClose }: { u?: UserItem; onClose: () => void }) {
  const { isOwner } = useAuth()
  const { data: lk } = useLookups()
  const [f, setF] = useState({ fullName: u?.fullName ?? '', email: u?.email ?? '', username: u?.username ?? '', password: '', role: u?.role ?? (isOwner ? 'Manager' : 'Driver'), driverId: u?.driverId ?? '', isActive: u?.isActive ?? true })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const isDriver = f.role === 'Driver'
  const drivers = lk?.drivers ?? []
  const account = useOperatorAccount(drivers.find((d) => d.id === f.driverId)?.name ?? '')
  const roles: Record<string, string> = u
    ? (isDriver ? { Driver: 'Operatör' } : { Owner: 'Patron', Manager: 'Yönetici' })
    : (isOwner ? { Owner: 'Patron', Manager: 'Yönetici', Driver: 'Operatör' } : { Driver: 'Operatör' })
  const save = useAction(() => {
    if (u) return api.put(`/users/${u.id}`, { fullName: f.fullName, email: f.email, username: f.username || null, role: f.role, isActive: f.isActive })
    if (isDriver) return api.post('/users', { ...account.body(), role: 'Driver', driverId: f.driverId })
    return api.post('/users', { fullName: f.fullName, email: f.email, password: f.password, role: f.role })
  }, { success: 'Kullanıcı kaydedildi', invalidate: ['users', 'drivers', 'driver'], onSuccess: onClose })
  const submit = () => {
    const problem = !u && isDriver ? (f.driverId ? account.problem() : 'Operatör seçin') : null
    if (problem) toast.error(problem); else save.mutate(undefined)
  }
  return (
    <Sheet open onClose={onClose} title={u ? 'Kullanıcıyı düzenle' : 'Kullanıcı ekle'} description={isDriver ? 'Operatör kullanıcı adı ve şifresiyle giriş yapar.' : 'E-posta ve şifresiyle giriş yapar.'} footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>}>
      <div className="space-y-3">
        <Field label="Rol"><Select value={f.role} onChange={set('role')} options={options(roles)} /></Field>
        {!u && isDriver ? <>
          <Field label="Bağlı operatör kaydı" hint="Hesabı olmayan operatörü seçin"><Select value={f.driverId} onChange={set('driverId')} placeholder="Seçin" options={drivers.map((d) => ({ value: d.id, label: d.name }))} /></Field>
          {account.fields}
        </> : <>
          {isDriver
            ? <Field label="Kullanıcı adı"><Input value={f.username} onChange={set('username')} autoCapitalize="none" spellCheck={false} disabled={u?.isShared} /></Field>
            : <Field label="Ad soyad"><Input value={f.fullName} onChange={set('fullName')} /></Field>}
          <Field label="E-posta" hint={u?.isShared ? 'Hesap başka bir şirkete de bağlı; e-posta ve kullanıcı adı değiştirilemez.' : undefined}><Input type="email" value={f.email} onChange={set('email')} disabled={u?.isShared} /></Field>
        </>}
        {!u && !isDriver && <Field label="İlk şifre" hint="Kişiye siz iletin"><Input value={f.password} onChange={set('password')} placeholder="En az 6 karakter" /></Field>}
        {u && <Toggle checked={f.isActive} onChange={(v) => setF({ ...f, isActive: v })} label="Aktif" hint="Pasif kullanıcı bu şirkete giriş yapamaz" />}
      </div>
    </Sheet>
  )
}

function ResetPassword({ u, onClose }: { u: UserItem; onClose: () => void }) {
  const [pw, setPw] = useState('')
  const save = useAction(() => api.post(`/users/${u.id}/reset-password`, { newPassword: pw }), { success: 'Şifre sıfırlandı', onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={`Şifre sıfırla · ${u.fullName}`} description="Kullanıcı bu şifreyle girer ve ilk girişte şifresini değiştirmesi istenir." footer={<Button className="w-full" disabled={pw.length < 6} loading={save.isPending} onClick={() => save.mutate(undefined)}>Kaydet</Button>}>
      <Field label="Yeni şifre" hint="Kullanıcıya iletin; ilk girişte değiştirmesi istenir."><Input value={pw} onChange={(e) => setPw(e.target.value)} /></Field>
    </Sheet>
  )
}

/* ============================ ŞİRKET AYARLARI ============================ */
export function SettingsPage() {
  const { refresh } = useAuth()
  const q = useQuery({ queryKey: ['settings'], queryFn: () => api.get<CompanySettings>('/company/settings') })
  const [f, setF] = useState<Record<string, string | boolean> | null>(null)
  useEffect(() => {
    if (q.data && !f) setF({
      name: q.data.name, taxNumber: q.data.taxNumber ?? '', address: q.data.address ?? '',
      standardDailyHours: numStr(q.data.standardDailyHours), overtimeMultiplier: numStr(q.data.overtimeMultiplier),
      showEarningsToDrivers: q.data.showEarningsToDrivers, serviceDueWarningHours: String(q.data.serviceDueWarningHours),
    })
  }, [q.data, f])
  const save = useAction(() => api.put('/company/settings', {
    ...f, standardDailyHours: parseNum(f!.standardDailyHours as string), overtimeMultiplier: parseNum(f!.overtimeMultiplier as string),
    serviceDueWarningHours: parseNum(f!.serviceDueWarningHours as string), taxNumber: f!.taxNumber || null, address: f!.address || null,
  }), { success: 'Ayarlar kaydedildi', invalidate: ['settings'], onSuccess: () => void refresh() })
  if (q.isLoading || !f) return <Spinner />
  const set = (k: string) => (e: { target: { value: string } }) => setF({ ...f, [k]: e.target.value })
  return (
    <div className="max-w-2xl">
      <PageHeader title="Şirket ayarları" />
      <Card className="space-y-4">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Şirket adı" className="col-span-2"><Input value={f.name as string} onChange={set('name')} /></Field>
          <Field label="Vergi no" className="col-span-2"><Input value={f.taxNumber as string} onChange={set('taxNumber')} /></Field>
          <Field label="Adres" className="col-span-2"><Input value={f.address as string} onChange={set('address')} /></Field>
        </div>
        <div className="grid grid-cols-2 gap-3 border-t border-stone-100 pt-4">
          <Field label="Günlük normal çalışma (saat)" hint="Varsayılan: bunun üstü fazla mesai sayılır. Operatörün ücretinde ayrı süre verilebilir veya fazla mesai kapatılabilir."><NumInput value={f.standardDailyHours as string} onChange={set('standardDailyHours')} /></Field>
          <Field label="Fazla mesai çarpanı" hint="Fazla mesai ücreti girilmemişse: saat ücreti × çarpan (örn 1,5)"><NumInput value={f.overtimeMultiplier as string} onChange={set('overtimeMultiplier')} /></Field>
          <Field label="Bakım uyarısı (kala saat)" hint="Bakıma bu kadar saat kala uyar"><NumInput value={f.serviceDueWarningHours as string} onChange={set('serviceDueWarningHours')} /></Field>
        </div>
        <Toggle checked={f.showEarningsToDrivers as boolean} onChange={(v) => setF({ ...f, showEarningsToDrivers: v })}
          label="Operatörler kendi kazancını ve bakiyesini görsün" hint="Kapalıysa operatörler yalnızca saat/sefer bilgisini görür" />
        <Button loading={save.isPending} onClick={() => save.mutate(undefined)}>Kaydet</Button>
      </Card>
    </div>
  )
}

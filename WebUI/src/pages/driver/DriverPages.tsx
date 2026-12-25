import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import { ClipboardList, Fuel, Receipt, AlertCircle, KeyRound } from 'lucide-react'
import { api } from '../../lib/api'
import { useAuth } from '../../lib/auth'
import { useAction } from '../../lib/hooks'
import { dateTr, L, label, num, presetRange, timeShort, tl, workQuantity } from '../../lib/format'
import type { DriverDashboard, DriverStatement } from '../../lib/types'
import { Button, Card, ErrorBox, Field, Input, PageHeader, RangePicker, Spinner, Stat, Table } from '../../components/ui'
import { ExpenseForm, FuelForm, WorkLogForm } from '../../components/RecordForms'
import { CustomNote } from '../../components/CustomAmount'
import { StatusBadges } from '../RecordsPages'

export function DriverHome() {
  const { data, isLoading, error } = useQuery({ queryKey: ['driver-dashboard'], queryFn: () => api.get<DriverDashboard>('/dashboard/driver') })
  const nav = useNavigate()
  const [form, setForm] = useState<'work' | 'fuel' | 'expense' | null>(null)

  if (isLoading) return <Spinner />
  if (error) return <ErrorBox error={error} />
  const d = data!
  return (
    <div className="space-y-4">
      <div>
        <div className="text-sm text-stone-500">{dateTr(d.today)}</div>
        <h1 className="text-2xl font-extrabold">Bugün</h1>
      </div>

      <div className="grid grid-cols-3 gap-2">
        <BigAction icon={ClipboardList} label="Puantaj gir" onClick={() => setForm('work')} primary />
        <BigAction icon={Fuel} label="Yakıt gir" onClick={() => setForm('fuel')} />
        <BigAction icon={Receipt} label="Masraf gir" onClick={() => setForm('expense')} />
      </div>

      {d.correctedRecordsThisMonth > 0 && (
        <Link to="/worklogs" className="flex items-center gap-2 rounded-[14px] bg-brand-50 p-3 text-sm text-brand-700 ring-1 ring-brand-200">
          <AlertCircle className="size-5 shrink-0" /> Bu ay {d.correctedRecordsThisMonth} kaydınız patron tarafından düzeltildi. Görmek için dokunun.
        </Link>
      )}

      <Card>
        <div className="mb-2 font-semibold">Bugünkü puantaj</div>
        {d.todayLogs.length === 0 ? (
          <div className="flex items-center justify-between gap-2 text-sm text-stone-500">
            Bugün henüz puantaj girmediniz.
            <Button size="sm" onClick={() => setForm('work')}>Şimdi gir</Button>
          </div>
        ) : (
          <div className="divide-y divide-stone-100">
            {d.todayLogs.map((w) => (
              <div key={w.id} className="flex items-center justify-between py-2">
                <div>
                  <div className="font-medium">{w.machineName ?? '—'} {w.siteName && <span className="text-stone-500">· {w.siteName}</span>}</div>
                  <div className="text-xs text-stone-500">{w.startTime ? `${timeShort(w.startTime)}–${timeShort(w.endTime)} · ` : ''}{w.tripCount && w.billingUnit !== 'Trip' ? `${w.tripCount} sefer` : ''}</div>
                  <div className="mt-1"><StatusBadges status={w.status} isCorrected={w.isCorrected} alerts={0} /></div>
                </div>
                <div className="tabular text-right font-semibold"><div className="text-xl font-bold">{num(workQuantity(w))} {L.billingShort[w.billingUnit]}</div>{d.showEarnings && w.driverCost != null && <div className="text-sm font-bold text-emerald-700">{tl(w.driverCost)}</div>}</div>
              </div>
            ))}
          </div>
        )}
        {d.lastMeterReading != null && <div className="mt-2 text-xs text-stone-500">Son sayaç: {num(d.lastMeterReading)}</div>}
      </Card>

      <div>
        <div className="mb-2 text-sm font-semibold text-stone-600">Bu ay</div>
        <div className="grid grid-cols-2 gap-2">
          {d.showEarnings && <Stat label="Güncel alacağınız" value={tl(d.currentBalance)} sub="ödenmemiş toplam" tone="good" onClick={() => nav('/account')} />}
          {d.showEarnings && <Stat label="Bu ay kazancınız" value={tl(d.monthEarnings)} />}
          <Stat label="Çalışılan gün" value={d.monthDays} />
          <Stat label="Toplam saat" value={num(d.monthHours)} sub={d.monthOvertimeHours ? `${num(d.monthOvertimeHours)} sa fazla mesai` : undefined} />
          <Stat label="Sefer" value={num(d.monthTrips)} />
          <Stat label="Alınan yakıt" value={`${num(d.monthFuelLiters)} lt`} />
          {d.pendingRecords > 0 && <Stat label="Onay bekleyen kayıt" value={d.pendingRecords} sub="patron onaylayacak" tone="warn" onClick={() => nav('/worklogs?status=Pending')} />}
        </div>
      </div>

      {form === 'work' && <WorkLogForm open mode="create" onClose={() => setForm(null)} />}
      {form === 'fuel' && <FuelForm open mode="create" onClose={() => setForm(null)} />}
      {form === 'expense' && <ExpenseForm open mode="create" onClose={() => setForm(null)} />}
    </div>
  )
}

function BigAction({ icon: Icon, label, onClick, primary }: { icon: typeof Fuel; label: string; onClick: () => void; primary?: boolean }) {
  return (
    <button onClick={onClick}
      className={`flex aspect-square flex-col items-center justify-center gap-2.5 rounded-[22px] border text-sm font-semibold shadow-card transition active:scale-95 ${primary ? 'border-olive-800 bg-olive-panel text-cream' : 'border-stone-200 bg-white text-stone-900'}`}>
      <span className={`grid size-14 place-items-center rounded-full ${primary ? 'bg-gold text-stone-900' : 'bg-cream text-stone-800'}`}><Icon className="size-7" /></span>{label}
    </button>
  )
}

/** Hesabım: ekstre (patron izin verdiyse) ve şifre değiştirme. Yöneticiler de şifre için kullanır. */
export function AccountPage() {
  const { user, isManager } = useAuth()
  const canSeeStatement = !isManager && user?.showEarningsToDrivers
  return (
    <div className="space-y-6">
      <PageHeader title="Hesabım" subtitle={`${user?.fullName} · ${L.role[user?.role ?? '']} · ${user?.username ?? user?.email}`} />
      {canSeeStatement && <MyStatement />}
      <ChangePassword />
    </div>
  )
}

function MyStatement() {
  const [range, setRange] = useState(presetRange('month'))
  const { data, isLoading, error } = useQuery({
    queryKey: ['reports', 'my-statement', range],
    queryFn: () => api.get<DriverStatement>('/reports/driver-statement', { from: range.from, to: range.to }),
  })
  return (
    <div>
      <h2 className="mb-2 text-lg font-semibold">Hesap ekstresi</h2>
      <RangePicker value={range} onChange={setRange} />
      <div className="mt-3">
        {isLoading ? <Spinner /> : error ? <ErrorBox error={error} /> : <StatementView s={data!} />}
      </div>
    </div>
  )
}

export function StatementView({ s }: { s: DriverStatement }) {
  const b = s.balance
  const paid = s.lines.reduce((a, l) => a + l.paidAmount, 0)
  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
        <Stat label="Devreden" value={tl(b.openingBalance)} />
        <Stat label="Hakediş" value={tl(b.totalEarned)} sub={`${b.daysWorked} gün · ${num(b.hours)} sa`} />
        <Stat label="Ödenen" value={tl(b.totalPaid)} />
        <Stat label="Kalan (alacak)" value={tl(b.closingBalance)} tone={b.closingBalance > 0 ? 'warn' : 'good'} />
      </div>
      <div className="rounded-[14px] bg-white p-3 text-sm ring-1 ring-stone-200">
        <div className="grid grid-cols-2 gap-x-6 gap-y-1">
          <span className="text-stone-500">Çalışma ücreti</span><span className="tabular text-right font-semibold">{tl(b.workEarnings)}</span>
          {b.salaryAccrual > 0 && <><span className="text-stone-500">Aylık maaş tahakkuku</span><span className="tabular text-right font-semibold">{tl(b.salaryAccrual)}</span></>}
          {b.reimbursable > 0 && <><span className="text-stone-500">Cepten ödenen masraf</span><span className="tabular text-right font-semibold">{tl(b.reimbursable)}</span></>}
          {b.bonus > 0 && <><span className="text-stone-500">Prim</span><span className="tabular text-right font-semibold">{tl(b.bonus)}</span></>}
          {b.advance > 0 && <><span className="text-stone-500">Avans</span><span className="tabular text-right font-semibold">−{tl(b.advance)}</span></>}
          {b.salaryPaid > 0 && <><span className="text-stone-500">Maaş ödemesi</span><span className="tabular text-right font-semibold">−{tl(b.salaryPaid)}</span></>}
          {b.reimbursementPaid > 0 && <><span className="text-stone-500">Masraf iadesi</span><span className="tabular text-right font-semibold">−{tl(b.reimbursementPaid)}</span></>}
          {b.deduction > 0 && <><span className="text-stone-500">Kesinti</span><span className="tabular text-right font-semibold">−{tl(b.deduction)}</span></>}
        </div>
        {b.pendingRecords > 0 && <div className="mt-2 text-xs text-amber-700">{b.pendingRecords} kayıt onay bekliyor; tutarlar değişebilir.</div>}
      </div>
      {s.lines.length > 0 && (
        <Table head={['Tarih', 'Makine', 'Şantiye', 'Saat', 'Sefer / m³ / kg', 'Tarife', 'Tutar', 'Ödenen', 'Kalan', '']}
          foot={<tr className="tabular"><td colSpan={3}>Toplam</td><td>{num(b.hours)}</td><td>{num(b.trips)} sefer</td><td /><td>{tl(b.workEarnings)}</td><td>{tl(paid)}</td><td>{tl(b.workEarnings - paid)}</td><td /></tr>}>
          {s.lines.map((l) => (
            <tr key={l.workLogId}>
              <td>{dateTr(l.date)}</td><td>{l.machineName ?? '—'}</td><td>{l.siteName ?? '—'}</td>
              <td className="tabular">{num(l.hours)}{l.overtimeHours ? <span className="text-xs text-stone-500"> (+{num(l.overtimeHours)} fm)</span> : null}</td>
              <td className="tabular">{[l.tripCount ? `${num(l.tripCount)} sefer` : null, l.volumeM3 ? `${num(l.volumeM3)} m³` : null, l.weightKg ? `${num(l.weightKg)} kg` : null].filter(Boolean).join(' · ')}</td>
              <td className="tabular">{tl(l.payRate)}{L.payUnit[l.payType]}</td>
              <td className="tabular font-bold">{tl(l.cost)}<CustomNote normal={l.normalCost} /></td><td className="tabular font-semibold">{tl(l.paidAmount)}</td><td className={`tabular font-bold ${l.cost > l.paidAmount ? 'text-amber-700' : ''}`}>{tl(l.cost - l.paidAmount)}</td>
              <td><StatusBadges status={l.status} isCorrected={l.isCorrected} alerts={0} isPaid={l.cost > 0 ? l.paidAmount >= l.cost : null} partial={l.paidAmount > 0} short /></td>
            </tr>
          ))}
        </Table>
      )}
      {s.reimbursements.length > 0 && (
        <Table head={['Tarih', 'Cepten ödenen', 'Açıklama', 'Tutar']}>
          {s.reimbursements.map((r, i) => <tr key={i}><td>{dateTr(r.date)}</td><td>{r.kind}</td><td>{r.description}</td><td className="tabular font-semibold">{tl(r.amount)}</td></tr>)}
        </Table>
      )}
      {s.payments.length > 0 && (
        <Table head={['Tarih', 'Ödeme', 'Yöntem', 'Ödenen puantajlar', 'Açıklama', 'Tutar']}>
          {s.payments.map((p) => <tr key={p.id}><td>{dateTr(p.date)}</td><td>{label(L.driverPaymentType, p.type)}</td><td>{label(L.paymentMethod, p.method)}</td><td>{p.allocations.length ? p.allocations.map((a) => dateTr(a.date, false)).join(', ') : p.settlementId || p.isSettlementEntry ? 'Hesap kapatma' : '—'}</td><td>{p.description}</td><td className="tabular font-bold">{tl(p.amount)}</td></tr>)}
        </Table>
      )}
    </div>
  )
}

function ChangePassword() {
  const [f, setF] = useState({ currentPassword: '', newPassword: '', again: '' })
  const save = useAction(() => api.post('/auth/change-password', { currentPassword: f.currentPassword, newPassword: f.newPassword }), {
    success: 'Şifreniz değişti', onSuccess: () => setF({ currentPassword: '', newPassword: '', again: '' }),
  })
  const mismatch = f.again && f.again !== f.newPassword
  return (
    <Card className="max-w-md">
      <div className="mb-3 flex items-center gap-2 font-semibold"><KeyRound className="size-4" /> Şifre değiştir</div>
      <div className="space-y-3">
        <Field label="Mevcut şifre"><Input type="password" autoComplete="current-password" value={f.currentPassword} onChange={(e) => setF({ ...f, currentPassword: e.target.value })} /></Field>
        <Field label="Yeni şifre"><Input type="password" autoComplete="new-password" value={f.newPassword} onChange={(e) => setF({ ...f, newPassword: e.target.value })} /></Field>
        <Field label="Yeni şifre (tekrar)" hint={mismatch ? <span className="text-red-600">Şifreler aynı değil</span> : undefined}>
          <Input type="password" autoComplete="new-password" value={f.again} onChange={(e) => setF({ ...f, again: e.target.value })} />
        </Field>
        <Button loading={save.isPending} disabled={!f.currentPassword || f.newPassword.length < 6 || !!mismatch} onClick={() => save.mutate(undefined)}>Kaydet</Button>
      </div>
    </Card>
  )
}

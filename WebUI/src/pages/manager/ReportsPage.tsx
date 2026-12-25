import { useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router-dom'
import { AlertTriangle, FileSpreadsheet, Printer } from 'lucide-react'
import { api, type Params } from '../../lib/api'
import { useAuth } from '../../lib/auth'
import { useAction, useLookups } from '../../lib/hooks'
import { dateTr, L, label, num, presetRange, timeShort, tl, unitPrice, type Range } from '../../lib/format'
import type { CustomerBalance, CustomerBalances, DriverStatement, MachineReportItem, MachineStatement, Overview, PayrollSummary, SiteReportItem, SiteStatement, WorkLine } from '../../lib/types'
import { Badge, Button, cx, Empty, ErrorBox, PageHeader, RangePicker, Select, Spinner, Stat, Table, Tabs } from '../../components/ui'
import { CustomNote } from '../../components/CustomAmount'
import { toast } from '../../components/toast'
import { StatementView } from '../driver/DriverPages'
import { StatusBadges } from '../RecordsPages'

const TABS = [
  { value: 'overview', label: 'Genel özet (ciro)' },
  { value: 'payroll', label: 'Tüm operatörler' },
  { value: 'driver', label: 'Tek operatör' },
  { value: 'statement', label: 'Müşteri hakediş' },
  { value: 'customers', label: 'Müşteri alacakları' },
  { value: 'machines', label: 'Makineler' },
  { value: 'sites', label: 'Şantiyeler' },
] as const
type Tab = (typeof TABS)[number]['value']

export function ReportsPage() {
  const { user } = useAuth()
  const { data: lk } = useLookups()
  const [sp] = useSearchParams()
  const [tab, setTab] = useState<Tab>(() => TABS.find((t) => t.value === sp.get('tab'))?.value ?? 'overview')
  const [range, setRange] = useState<Range>(presetRange('month'))
  const [driverId, setDriverId] = useState(sp.get('driverId') ?? '')
  const [machineId, setMachineId] = useState('')
  const [customerId, setCustomerId] = useState('')
  const [siteId, setSiteId] = useState('')
  const [onlyApproved, setOnlyApproved] = useState(false)
  const [hideDrivers, setHideDrivers] = useState(false)

  const pickDriver = (id: string) => { setDriverId(id); setTab('driver') }
  const pickStatement = (customer: string, site = '') => { setCustomerId(customer); setSiteId(site); setTab('statement') }

  /** Açık sekmenin Excel isteği; eksik seçim varsa uyarı metni. */
  const excel: { params: Params; missing?: string } = {
    overview: { params: { kind: 'Overview' } },
    payroll: { params: { kind: 'Payroll' } },
    driver: { params: { kind: 'Driver', driverId }, missing: driverId ? undefined : 'Önce operatör seçin' },
    statement: { params: { kind: 'Statement', customerId, siteId, onlyApproved, hideDriverNames: hideDrivers }, missing: customerId || siteId ? undefined : 'Önce müşteri veya şantiye seçin' },
    customers: { params: { kind: 'Customers' } },
    machines: { params: machineId ? { kind: 'Machine', machineId } : { kind: 'Machines' } },
    sites: { params: { kind: 'Sites' } },
  }[tab]
  const download = useAction(() => api.download('/reports/excel', { ...excel.params, from: range.from, to: range.to }), { success: 'Excel dosyası indirildi' })

  return (
    <div>
      <div className="mb-4 hidden border-b-2 border-stone-800 pb-3 print:block">
        <div className="text-xl font-extrabold">{user?.companyName}</div>
        <div className="text-sm">{TABS.find((t) => t.value === tab)?.label} · {dateTr(range.from)} – {dateTr(range.to)}</div>
      </div>
      <div className="print:hidden">
        <PageHeader title="Raporlar" subtitle={`${dateTr(range.from)} – ${dateTr(range.to)}`}
          actions={<>
            <Button variant="success" loading={download.isPending} onClick={() => (excel.missing ? toast.error(excel.missing) : download.mutate(undefined))}><FileSpreadsheet className="size-4" /> Excel indir</Button>
            <Button variant="secondary" onClick={() => window.print()}><Printer className="size-4" /> Yazdır / PDF</Button>
          </>} />
        <Tabs value={tab} onChange={setTab} items={[...TABS]} />
        <div className="mb-4 space-y-2">
          <RangePicker value={range} onChange={setRange} presets={['week', 'month', 'lastMonth', 'last30', 'year']} />
          {tab === 'driver' && <Select size="sm" className="max-w-sm" value={driverId} onChange={(e) => setDriverId(e.target.value)} placeholder="Operatör seçin" options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} />}
          {tab === 'machines' && <Select size="sm" className="max-w-sm" value={machineId} onChange={(e) => setMachineId(e.target.value)} placeholder="Tüm makineler" options={(lk?.machines ?? []).map((m) => ({ value: m.id, label: m.name }))} />}
          {tab === 'statement' && (
            <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
              <Select size="sm" className="sm:w-auto sm:min-w-56" value={customerId} searchable onChange={(e) => { setCustomerId(e.target.value); setSiteId('') }} placeholder="Müşteri seçin" options={(lk?.customers ?? []).map((c) => ({ value: c.id, label: c.name }))} />
              <Select size="sm" className="sm:w-auto sm:min-w-56" value={siteId} searchable onChange={(e) => setSiteId(e.target.value)} placeholder={customerId ? 'Tüm şantiyeleri' : 'veya şantiye seçin'}
                options={(lk?.allSites ?? []).filter((s) => !customerId || s.customerId === customerId).map((s) => ({ value: s.id, label: s.isActive ? s.name : `${s.name} (kapalı)` }))} />
              <Check checked={onlyApproved} onChange={setOnlyApproved}>Yalnızca onaylı</Check>
              <Check checked={hideDrivers} onChange={setHideDrivers}>Operatör adlarını gizle</Check>
            </div>
          )}
        </div>
      </div>
      {tab === 'overview' && <OverviewTab range={range} onCustomer={pickStatement} />}
      {tab === 'payroll' && <Payroll range={range} onPick={pickDriver} />}
      {tab === 'driver' && <DriverStatementTab range={range} driverId={driverId} name={lk?.drivers.find((d) => d.id === driverId)?.name} />}
      {tab === 'statement' && <StatementTab range={range} customerId={customerId} siteId={siteId} onlyApproved={onlyApproved} hideDrivers={hideDrivers} />}
      {tab === 'customers' && <CustomersTab range={range} onPick={pickStatement} />}
      {tab === 'machines' && (machineId ? <MachineTab range={range} machineId={machineId} /> : <Machines range={range} onPick={setMachineId} />)}
      {tab === 'sites' && <Sites range={range} onPick={(id) => pickStatement(lk?.allSites.find((s) => s.id === id)?.customerId ?? '', id)} />}
    </div>
  )
}

const Check = ({ checked, onChange, children }: { checked: boolean; onChange: (v: boolean) => void; children: ReactNode }) => (
  <label className="flex items-center gap-2 text-sm"><input type="checkbox" className="size-4 accent-olive-800" checked={checked} onChange={(e) => onChange(e.target.checked)} /> {children}</label>
)
const Link2 = ({ onClick, children }: { onClick: () => void; children: ReactNode }) => (
  <button type="button" onClick={onClick} className="text-left font-semibold text-stone-900 underline decoration-stone-300 underline-offset-4 hover:decoration-brand-500 print:no-underline">{children}</button>
)
const Title = ({ children }: { children: ReactNode }) => <h2 className="mb-2 text-base font-bold">{children}</h2>
const money = (v: number) => (v < 0 ? 'text-red-600' : 'text-emerald-700')

/** Sorgu durumunu tek yerden gösterir. */
function Load<T>({ q, children }: { q: { data?: T; isLoading: boolean; error: unknown }; children: (d: T) => ReactNode }) {
  if (q.isLoading) return <Spinner />
  if (q.error) return <ErrorBox error={q.error} />
  return q.data ? children(q.data) : null
}

/* ====================== GENEL ÖZET ====================== */
function Lines({ title, rows, total, totalLabel, tone }: { title: string; rows: { label: string; value: number; note?: string }[]; total: number; totalLabel: string; tone?: string }) {
  return (
    <section className="break-inside-avoid rounded-[14px] border border-stone-200 bg-white p-4 shadow-card">
      <div className="eyebrow mb-2 text-brand-600">{title}</div>
      <dl className="tabular divide-y divide-stone-100 text-sm">
        {rows.map((r) => (
          <div key={r.label} className="flex items-baseline justify-between gap-3 py-2">
            <dt className="text-stone-600">{r.label}{r.note && <span className="block text-xs text-stone-400">{r.note}</span>}</dt>
            <dd className="font-medium">{tl(r.value)}</dd>
          </div>
        ))}
        <div className="flex items-baseline justify-between gap-3 pt-3">
          <dt className="font-bold">{totalLabel}</dt><dd className={cx('font-display text-lg font-extrabold', tone)}>{tl(total)}</dd>
        </div>
      </dl>
    </section>
  )
}

function OverviewTab({ range, onCustomer }: { range: Range; onCustomer: (id: string) => void }) {
  const q = useQuery({ queryKey: ['reports', 'overview', range], queryFn: () => api.get<Overview>('/reports/overview', { from: range.from, to: range.to }) })
  return (
    <Load q={q}>{(o) => {
      const checks = [
        o.unpricedWorkLogs > 0 && `${o.unpricedWorkLogs} puantajın müşteri tutarı 0 TL (fiyat girilmemiş); ciro eksik görünür.`,
        o.workLogsWithoutCustomer > 0 && `${o.workLogsWithoutCustomer} puantajın müşterisi belli değil; şantiyesini veya şantiyenin müşterisini seçin.`,
        o.pendingWorkLogs > 0 && `${o.pendingWorkLogs} puantaj onay bekliyor; tutarlar yine de dahil.`,
      ].filter(Boolean) as string[]
      const only = <T extends { value: number }>(rows: T[]) => rows.filter((r) => r.value !== 0)
      return (
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-2 lg:grid-cols-4">
            <Stat label="Ciro" value={tl(o.billing)} sub={`${o.workLogCount} puantaj · ${num(o.hours)} saat`} />
            <Stat label="Toplam gider" value={tl(o.totalCost)} />
            <Stat label="Net kâr" value={tl(o.netProfit)} tone={o.netProfit < 0 ? 'danger' : 'good'} sub={o.billing > 0 ? `kâr oranı %${num(Math.round((o.netProfit / o.billing) * 100))}` : undefined} />
            <Stat label="Kasa farkı" value={tl(o.netCash)} tone={o.netCash < 0 ? 'danger' : 'default'} sub="giren − çıkan para" />
            <Stat label="Müşterilerden alınacak" value={tl(o.customerReceivable)} tone={o.customerReceivable > 0 ? 'warn' : 'default'} sub="dönem sonunda" />
            <Stat label="Müşterilerden alınan" value={tl(o.customerReceived)} sub={o.customerAdvance ? `${tl(o.customerAdvance)} peşinat` : undefined} />
            <Stat label="Operatörlere ödenecek" value={tl(o.driverOwed)} tone={o.driverOwed > 0 ? 'warn' : 'default'} sub="dönem sonunda" />
            <Stat label="Operatörlere ödenen" value={tl(o.driverPaid)} />
          </div>
          {checks.length > 0 && (
            <div className="space-y-1 rounded-[14px] border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
              {checks.map((c) => <div key={c} className="flex gap-2"><AlertTriangle className="mt-0.5 size-4 shrink-0" /> {c}</div>)}
            </div>
          )}
          <div className="grid items-start gap-4 lg:grid-cols-3 print:grid-cols-2">
            <Lines title="Ciro" total={o.billing} totalLabel="Toplam ciro" rows={only([
              { label: 'Saatlik işler', value: o.hourlyBilling }, { label: 'Sefer işleri', value: o.tripBilling }, { label: 'Metreküp işleri', value: o.volumeBilling }, { label: 'Kilogram işleri', value: o.weightBilling },
            ])} />
            <Lines title="Giderler" total={o.totalCost} totalLabel="Toplam gider" rows={only([
              { label: 'Operatör puantaj kazançları', value: o.driverWork }, { label: 'Aylık maaşlar', value: o.driverSalary }, { label: 'Prim', value: o.driverBonus }, { label: 'Kesinti', value: -o.driverDeduction },
              { label: 'Yakıt', value: o.fuelAmount, note: `${num(o.fuelLiters)} litre · ${o.fuelByMethod.map((m) => `${label(L.paymentMethod, m.key)} ${tl(m.amount)}`).join(' · ')}` },
              ...o.expensesByCategory.map((e) => ({ label: `Masraf: ${label(L.expenseCategory, e.key)}`, value: e.amount, note: `${e.count} kayıt` })),
              { label: 'Makine bakımı', value: o.maintenanceCost }, { label: 'Kiralık makine', value: o.rentalCost, note: 'çalışılan saat × kira' },
            ])} />
            <Lines title="Kasa: giren ve çıkan para" total={o.netCash} totalLabel="Kasa farkı" tone={money(o.netCash)} rows={only([
              { label: 'Müşteri ödemeleri', value: o.customerReceived - o.customerAdvance }, { label: 'Müşteri peşinatları', value: o.customerAdvance },
              { label: 'Operatörlere ödenen', value: -o.driverPaid }, { label: 'Şirketin ödediği yakıt', value: -o.companyPaidFuel }, { label: 'Şirketin ödediği masraf', value: -o.companyPaidExpense }, { label: 'Bakım', value: -o.maintenanceCost },
            ])} />
          </div>
          {o.customers.length > 0 && <div><Title>Müşteriler</Title><BalanceTable rows={o.customers} onPick={onCustomer} /></div>}
          <p className="text-xs text-stone-500">Ciro ve kâr yapılan işe göredir, parası alınmamış işler de dahildir. Kasa farkı ise bu tarihlerde gerçekten giren ve çıkan paradır. Operatörün cebinden ödediği yakıt ve masraf, yakıt/masraf kalemlerinin içindedir; kiralık makine bedeli kasadan ayrıca düşülmez.</p>
        </div>
      )
    }}</Load>
  )
}

/* ====================== MÜŞTERİLER ====================== */
function BalanceTable({ rows, onPick, total }: { rows: CustomerBalance[]; onPick: (id: string) => void; total?: CustomerBalance }) {
  const cells = (c: CustomerBalance) => <>
    <td>{tl(c.openingBalance)}</td><td>{tl(c.billed)}</td><td>{tl(c.advanceReceived)}</td><td>{tl(c.paymentReceived)}</td>
    <td className={cx('font-bold', c.closingBalance > 0 ? 'text-amber-700' : 'text-emerald-700')}>{tl(c.closingBalance)}{c.closingBalance < 0 && <div className="text-xs font-normal">içeride peşinatı var</div>}</td>
  </>
  return (
    <Table head={['Müşteri', 'Devreden', 'Yapılan iş', 'Alınan peşinat', 'Alınan ödeme', 'Kalan alacak']} foot={total && <tr className="tabular"><td>Toplam</td>{cells(total)}</tr>}>
      {rows.map((c) => <tr key={c.customerId ?? 'none'} className="tabular"><td>{c.customerId ? <Link2 onClick={() => onPick(c.customerId!)}>{c.customerName}</Link2> : <span className="text-stone-500">{c.customerName}</span>}</td>{cells(c)}</tr>)}
    </Table>
  )
}

function CustomersTab({ range, onPick }: { range: Range; onPick: (id: string) => void }) {
  const q = useQuery({ queryKey: ['reports', 'customers', range], queryFn: () => api.get<CustomerBalances>('/reports/customers', { from: range.from, to: range.to }) })
  return (
    <Load q={q}>{(b) => !b.customers.length ? <Empty text="Bu aralıkta müşteri hareketi yok." /> : (
      <div className="space-y-4">
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
          <Stat label="Yapılan iş" value={tl(b.total.billed)} />
          <Stat label="Alınan" value={tl(b.total.advanceReceived + b.total.paymentReceived)} sub={b.total.advanceReceived ? `${tl(b.total.advanceReceived)} peşinat` : undefined} />
          <Stat label="Alınacak" value={tl(b.receivable)} tone={b.receivable > 0 ? 'warn' : 'good'} />
          <Stat label="İçerideki peşinat" value={tl(b.prepaid)} sub="henüz işi yapılmamış" />
        </div>
        <BalanceTable rows={b.customers} onPick={onPick} total={b.total} />
        <Link to="/customer-payments" className="inline-block text-sm font-semibold text-brand-600 print:hidden">Müşteri ödemesi / peşinat gir →</Link>
      </div>
    )}</Load>
  )
}

function StatementTab({ range, customerId, siteId, onlyApproved, hideDrivers }: { range: Range; customerId: string; siteId: string; onlyApproved: boolean; hideDrivers: boolean }) {
  const enabled = !!customerId || !!siteId
  const q = useQuery({
    queryKey: ['reports', 'site', customerId, siteId, onlyApproved, range],
    queryFn: () => api.get<SiteStatement>('/reports/site-statement', { customerId, siteId, onlyApproved, from: range.from, to: range.to }),
    enabled,
  })
  if (!enabled) return <Empty text="Müşteriye verilecek döküm için müşteri seçin. Tek bir şantiyesini isterseniz yanından şantiyeyi de seçin." />
  return (
    <Load q={q}>{(s) => {
      const single = !!s.siteId
      const quantities = [s.totalHours ? `${num(s.totalHours)} saat` : null, s.totalTrips ? `${num(s.totalTrips)} sefer` : null, s.totalVolumeM3 ? `${num(s.totalVolumeM3)} m³` : null, s.totalWeightKg ? `${num(s.totalWeightKg)} kg` : null].filter(Boolean).join(' · ')
      const totals = (t: { hours: number; trips: number; volumeM3: number; weightKg: number; billingAmount: number }) => <>{[t.hours, t.trips, t.volumeM3, t.weightKg].map((v, i) => <td key={i}>{v ? num(v) : '—'}</td>)}<td className="font-semibold">{tl(t.billingAmount)}</td></>
      return (
        <div className="space-y-4">
          <div className="rounded-[14px] bg-white p-4 ring-1 ring-stone-200">
            <div className="text-lg font-bold">{single ? s.siteName : s.customerName}</div>
            <div className="text-sm text-stone-500">{single ? s.customerName ?? 'Müşteri tanımsız' : 'Tüm şantiyeler'} · {dateTr(s.from)} – {dateTr(s.to)}{quantities && ` · ${quantities}`}</div>
            <dl className="tabular mt-3 max-w-md divide-y divide-stone-100 text-sm">
              {([
                ['Önceki dönemden devreden', s.openingBalance], ['Bu dönemde yapılan iş', s.totalBilling], ['Alınan peşinat', -s.advanceReceived], ['Alınan ödeme', -s.paymentReceived],
              ] as const).map(([name, v]) => <div key={name} className="flex justify-between gap-3 py-1.5"><dt className="text-stone-600">{name}</dt><dd className="font-medium">{tl(v)}</dd></div>)}
              <div className="flex items-baseline justify-between gap-3 pt-2.5"><dt className="font-bold">{s.closingBalance < 0 ? 'Müşterinin alacağı (kalan peşinat)' : 'Kalan borç'}</dt><dd className="font-display text-xl font-extrabold">{tl(Math.abs(s.closingBalance))}</dd></div>
            </dl>
            {s.unassignedPayments > 0 && <p className="mt-3 rounded-[10px] bg-amber-50 p-3 text-[13px] text-amber-800 print:hidden">Bu müşteriden şantiye belirtilmeden {tl(s.unassignedPayments)} alınmış; tek şantiye hesabına katılmaz. Şantiye seçimini kaldırırsanız hepsini birlikte görürsünüz.</p>}
            {s.pendingRecords > 0 && <div className="mt-2 text-xs text-amber-700 print:hidden">{s.pendingRecords} kayıt henüz onaylanmadı.</div>}
          </div>
          {!single && s.siteTotals.length > 1 && <div><Title>Şantiyeler</Title><Table head={['Şantiye', 'Saat', 'Sefer', 'm³', 'kg', 'Tutar']}>{s.siteTotals.map((m) => <tr key={m.siteName} className="tabular"><td>{m.siteName}</td>{totals(m)}</tr>)}</Table></div>}
          {s.machineTotals.length > 0 && <div><Title>Makineler</Title><Table head={['Makine', 'Saat', 'Sefer', 'm³', 'kg', 'Tutar']}>{s.machineTotals.map((m) => <tr key={m.machineName} className="tabular"><td>{m.machineName}</td>{totals(m)}</tr>)}</Table></div>}
          <div>
            <Title>Yapılan işler</Title>
            {!s.lines.length ? <Empty text="Bu aralıkta yapılan iş yok." /> : (
              <Table head={['Tarih', ...(single ? [] : ['Şantiye']), 'Makine', ...(hideDrivers ? [] : ['Operatör']), 'Saat aralığı', 'Miktar', 'Birim fiyat', 'Tutar', 'Mazot (₺/lt)', '']}
                foot={<tr className="tabular"><td colSpan={6 - (single ? 1 : 0) - (hideDrivers ? 1 : 0)}>Toplam</td><td /><td>{tl(s.totalBilling)}</td><td colSpan={2} /></tr>}>
                {s.lines.map((l, i) => (
                  <tr key={i} className="tabular">
                    <td>{dateTr(l.date)}</td>{!single && <td>{l.siteName ?? '—'}</td>}<td>{l.machineName ?? '—'}</td>{!hideDrivers && <td>{l.driverName}</td>}
                    <td>{l.startTime ? `${timeShort(l.startTime)}–${timeShort(l.endTime)}` : ''}</td>
                    <td>{num(l.quantity)} {L.billingShort[l.billingUnit]}</td><td>{unitPrice(l.billingHourlyRate)}</td><td className="font-semibold">{tl(l.billingAmount)}{l.isCustomAmount && <span className="block text-xs font-medium text-amber-700">Özel tutar</span>}</td>
                    <td className="text-stone-500">{l.dieselPrice != null ? num(l.dieselPrice) : '—'}</td>
                    <td className="print:hidden">{l.status === 'Pending' && <StatusBadges status={l.status} isCorrected={false} alerts={0} />}</td>
                  </tr>
                ))}
              </Table>
            )}
          </div>
          {s.payments.length > 0 && (
            <div>
              <Title>Alınan ödemeler</Title>
              <Table head={['Tarih', 'Tür', 'Şantiye', 'Yöntem', 'Açıklama', 'Tutar']} foot={<tr className="tabular"><td colSpan={5}>Toplam</td><td>{tl(s.advanceReceived + s.paymentReceived)}</td></tr>}>
                {s.payments.map((p) => <tr key={p.id} className="tabular"><td>{dateTr(p.date)}</td><td>{p.type === 'Advance' ? <Badge tone="blue">Peşinat</Badge> : 'Ödeme'}</td><td>{p.siteName ?? 'Tüm işler'}</td><td>{label(L.paymentMethod, p.method)}</td><td>{p.description}</td><td className="font-semibold">{tl(p.amount)}</td></tr>)}
              </Table>
            </div>
          )}
        </div>
      )
    }}</Load>
  )
}

/* ====================== OPERATÖRLER ====================== */
function Payroll({ range, onPick }: { range: Range; onPick: (id: string) => void }) {
  const q = useQuery({ queryKey: ['reports', 'payroll', range], queryFn: () => api.get<PayrollSummary>('/reports/payroll', { from: range.from, to: range.to }) })
  return (
    <Load q={q}>{(data) => {
      const t = data.total
      return (
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
            <Stat label="Toplam hakediş" value={tl(t.totalEarned)} />
            <Stat label="Bu tarihlerde ödenen" value={tl(t.advance + t.salaryPaid + t.reimbursementPaid)} sub={t.deduction ? `ayrıca ${tl(t.deduction)} kesinti` : undefined} />
            <Stat label="Operatörlere kalan borç" value={tl(t.closingBalance)} tone={t.closingBalance > 0 ? 'warn' : 'good'} />
            <Stat label="Toplam saat" value={num(t.hours)} sub={`${num(t.trips)} sefer`} />
          </div>
          {!data.drivers.length ? <Empty text="Bu aralıkta veri yok." /> : (
            <Table head={['Operatör', 'Gün', 'Saat', 'FM', 'Devreden', 'Çalışma', 'Maaş', 'Masraf', 'Prim', 'Hakediş', 'Avans', 'Ödenen + kesinti', 'Kalan', '']}
              foot={<tr className="tabular"><td>Toplam</td><td>{t.daysWorked}</td><td>{num(t.hours)}</td><td>{num(t.overtimeHours)}</td><td>{tl(t.openingBalance)}</td><td>{tl(t.workEarnings)}</td><td>{tl(t.salaryAccrual)}</td><td>{tl(t.reimbursable)}</td><td>{tl(t.bonus)}</td><td>{tl(t.totalEarned)}</td><td>{tl(t.advance)}</td><td>{tl(t.totalPaid)}</td><td>{tl(t.closingBalance)}</td><td /></tr>}>
              {data.drivers.map((d) => (
                <tr key={d.driverId} className="tabular">
                  <td><Link2 onClick={() => onPick(d.driverId)}>{d.driverName}</Link2><div className="text-xs font-normal text-stone-500">{label(L.employment, d.employmentType)}</div></td>
                  <td>{d.daysWorked}</td><td>{num(d.hours)}</td><td>{num(d.overtimeHours)}</td><td>{tl(d.openingBalance)}</td>
                  <td>{tl(d.workEarnings)}</td><td>{tl(d.salaryAccrual)}</td><td>{tl(d.reimbursable)}</td><td>{tl(d.bonus)}</td>
                  <td className="font-bold">{tl(d.totalEarned)}</td><td>{tl(d.advance)}</td><td className="font-semibold">{tl(d.totalPaid)}</td>
                  <td className={d.closingBalance > 0 ? 'font-bold text-amber-700' : 'font-bold'}>{tl(d.closingBalance)}</td>
                  <td>{d.pendingRecords > 0 && <span className="text-xs text-amber-700">{d.pendingRecords} bekleyen</span>}</td>
                </tr>
              ))}
            </Table>
          )}
          <p className="text-xs text-stone-500">Hakediş = çalışma ücreti (kayıt anındaki tarifeyle) + aylık maaş + operatörün cebinden ödediği masraflar + prim. Kalan = devreden + hakediş − ödemeler ve kesintiler. Ayrıntı için operatörün adına basın.</p>
        </div>
      )
    }}</Load>
  )
}

function DriverStatementTab({ range, driverId, name }: { range: Range; driverId: string; name?: string }) {
  const q = useQuery({
    queryKey: ['reports', 'statement', driverId, range],
    queryFn: () => api.get<DriverStatement>('/reports/driver-statement', { driverId, from: range.from, to: range.to }),
    enabled: !!driverId,
  })
  if (!driverId) return <Empty text="Hesabını görmek istediğiniz operatörü seçin." />
  return <><h2 className="mb-3 text-lg font-bold">{name}</h2><Load q={q}>{(s) => <StatementView s={s} />}</Load></>
}

/* ====================== MAKİNELER VE ŞANTİYELER ====================== */
/** Makinenin yaptığı iş, kendi biriminde. */
const machineWork = (r: MachineReportItem) => [r.workedHours ? `${num(r.workedHours)} sa` : null, r.trips ? `${num(r.trips)} sefer` : null, r.volumeM3 ? `${num(r.volumeM3)} m³` : null, r.weightKg ? `${num(r.weightKg)} kg` : null].filter(Boolean).join(' · ') || '—'

function Machines({ range, onPick }: { range: Range; onPick: (id: string) => void }) {
  const q = useQuery({ queryKey: ['reports', 'machines', range], queryFn: () => api.get<{ machines: MachineReportItem[] }>('/reports/machines', { from: range.from, to: range.to }) })
  return (
    <Load q={q}>{({ machines: rows }) => {
      if (!rows.length) return <Empty text="Makine yok." />
      const sum = (f: (r: MachineReportItem) => number) => tl(rows.reduce((a, r) => a + f(r), 0))
      return (
        <div className="space-y-2">
          <Table head={['Makine', 'Gün', 'Yapılan iş', 'Sayaç farkı', 'Yakıt lt', 'lt/saat', 'Müşteri tutarı', 'Operatör', 'Yakıt', 'Bakım', 'Masraf', 'Kira', 'Kâr', 'Bakıma']}
            foot={<tr className="tabular"><td colSpan={6}>Toplam</td><td>{sum((r) => r.billingAmount)}</td><td>{sum((r) => r.driverCost)}</td><td>{sum((r) => r.fuelAmount)}</td><td>{sum((r) => r.maintenanceCost)}</td><td>{sum((r) => r.expenseAmount)}</td><td>{sum((r) => r.rentalCost)}</td><td>{sum((r) => r.profit)}</td><td /></tr>}>
            {rows.map((r) => {
              const gap = r.meterType === 'HourMeter' && r.meterHours && r.workedHours ? r.workedHours - r.meterHours : 0
              return (
                <tr key={r.machineId} className="tabular">
                  <td><Link2 onClick={() => onPick(r.machineId)}>{r.machineName}</Link2><div className="text-xs font-normal text-stone-500">{label(L.machineType, r.type)} · {label(L.ownership, r.ownership)}</div></td>
                  <td>{r.workDays}</td><td>{machineWork(r)}</td>
                  <td className={Math.abs(gap) > 1 ? 'font-semibold text-red-600' : ''} title={gap ? `Girilen saatle fark: ${num(gap)} sa` : undefined}>{num(r.meterHours)} {L.meterUnit[r.meterType]}</td>
                  <td>{num(r.fuelLiters)}</td><td className="font-medium">{num(r.litersPerHour)}</td>
                  <td className="font-semibold">{tl(r.billingAmount)}</td><td className="font-semibold">{tl(r.driverCost)}</td><td>{tl(r.fuelAmount)}</td><td>{tl(r.maintenanceCost)}</td><td>{tl(r.expenseAmount)}</td><td>{tl(r.rentalCost)}</td>
                  <td className={cx('font-bold', money(r.profit))}>{tl(r.profit)}</td>
                  <td className={r.remainingToService != null && r.remainingToService <= 0 ? 'text-red-600' : ''}>{r.remainingToService != null ? num(r.remainingToService) : '—'}</td>
                </tr>
              )
            })}
          </Table>
          <p className="text-xs text-stone-500">lt/saat normalden yüksekse yakıt kaçağı işareti olabilir. Girilen saat ile saatmetre farkı 1 saati aşarsa kırmızı gösterilir. Gün gün döküm için makinenin adına basın.</p>
        </div>
      )
    }}</Load>
  )
}

function MachineTab({ range, machineId }: { range: Range; machineId: string }) {
  const q = useQuery({ queryKey: ['reports', 'machine', machineId, range], queryFn: () => api.get<MachineStatement>('/reports/machine-statement', { machineId, from: range.from, to: range.to }) })
  return (
    <Load q={q}>{(m) => (
      <div className="space-y-4">
        <h2 className="text-lg font-bold">{m.summary.machineName}</h2>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
          <Stat label="Müşteri tutarı" value={tl(m.summary.billingAmount)} sub={machineWork(m.summary)} />
          <Stat label="Operatör ücreti" value={tl(m.summary.driverCost)} />
          <Stat label="Yakıt" value={tl(m.summary.fuelAmount)} sub={`${num(m.summary.fuelLiters)} lt`} />
          <Stat label="Kâr" value={tl(m.summary.profit)} tone={m.summary.profit < 0 ? 'danger' : 'good'} sub="bakım, masraf ve kira düşülmüş" />
        </div>
        <div><Title>Çalışmalar</Title>{m.lines.length ? <WorkLines lines={m.lines} /> : <Empty text="Bu aralıkta çalışma yok." />}</div>
        {m.fuel.length > 0 && <div><Title>Yakıt</Title><Table head={['Tarih', 'Operatör', 'Litre', 'Litre fiyatı', 'Tutar', 'Kim ödedi']}>{m.fuel.map((f, i) => <tr key={i} className="tabular"><td>{dateTr(f.date)}</td><td>{f.driverName ?? '—'}</td><td>{num(f.liters)}</td><td>{tl(f.unitPrice)}</td><td className="font-semibold">{tl(f.amount)}</td><td>{label(L.paymentMethod, f.paymentMethod)}</td></tr>)}</Table></div>}
        {m.maintenance.length > 0 && <div><Title>Bakım</Title><Table head={['Tarih', 'Bakım', 'Tutar', 'Yapan', 'Açıklama']}>{m.maintenance.map((x, i) => <tr key={i} className="tabular"><td>{dateTr(x.date)}</td><td>{label(L.maintenanceType, x.type)}</td><td className="font-semibold">{tl(x.cost)}</td><td>{x.performedBy}</td><td>{x.description}</td></tr>)}</Table></div>}
      </div>
    )}</Load>
  )
}

function WorkLines({ lines }: { lines: WorkLine[] }) {
  const sum = (f: (l: WorkLine) => number) => tl(lines.reduce((a, l) => a + f(l), 0))
  return (
    <Table head={['Tarih', 'Operatör', 'Müşteri', 'Şantiye', 'Miktar', 'Birim fiyat', 'Müşteri tutarı', 'Operatör ücreti', 'Operatöre kalan']}
      foot={<tr className="tabular"><td colSpan={6}>Toplam</td><td>{sum((l) => l.billingAmount)}</td><td>{sum((l) => l.cost)}</td><td>{sum((l) => l.cost - l.paidAmount)}</td></tr>}>
      {lines.map((l) => (
        <tr key={l.id} className="tabular">
          <td>{dateTr(l.date)}</td><td>{l.driverName}</td><td>{l.customerName ?? '—'}</td><td>{l.siteName ?? '—'}</td>
          <td>{num(l.quantity)} {L.billingShort[l.billingUnit]}</td><td>{unitPrice(l.unitPrice)}</td><td className="font-semibold">{tl(l.billingAmount)}<CustomNote normal={l.normalBillingAmount} /></td><td className="font-semibold">{tl(l.cost)}<CustomNote normal={l.normalCost} /></td><td className={cx('font-semibold', l.cost > l.paidAmount && 'text-amber-700')}>{tl(l.cost - l.paidAmount)}</td>
        </tr>
      ))}
    </Table>
  )
}

function Sites({ range, onPick }: { range: Range; onPick: (id: string) => void }) {
  const q = useQuery({ queryKey: ['reports', 'sites', range], queryFn: () => api.get<{ sites: SiteReportItem[] }>('/reports/sites', { from: range.from, to: range.to }) })
  return (
    <Load q={q}>{({ sites: rows }) => {
      if (!rows.length) return <Empty text="Bu aralıkta şantiye verisi yok." />
      const sum = (f: (r: SiteReportItem) => number) => tl(rows.reduce((a, r) => a + f(r), 0))
      return (
        <Table head={['Şantiye', 'Müşteri', 'Gün', 'Saat', 'Sefer', 'm³', 'kg', 'Saatlik iş', 'Sefer/m³/kg işi', 'Toplam iş', 'Operatör', 'Yakıt', 'Masraf', 'Kâr']}
          foot={<tr className="tabular"><td colSpan={7}>Toplam</td><td>{sum((r) => r.hourlyBilling)}</td><td>{sum((r) => r.tripBilling)}</td><td>{sum((r) => r.totalBilling)}</td><td>{sum((r) => r.driverCost)}</td><td>{sum((r) => r.fuelAmount)}</td><td>{sum((r) => r.expenseAmount)}</td><td>{sum((r) => r.profit)}</td></tr>}>
          {rows.map((r) => (
            <tr key={r.siteId} className="tabular">
              <td><Link2 onClick={() => onPick(r.siteId)}>{r.siteName}</Link2></td><td>{r.customerName ?? '—'}</td><td>{r.workDays}</td><td>{num(r.hours)}</td><td>{num(r.trips)}</td><td>{num(r.volumeM3)}</td><td>{num(r.weightKg)}</td>
              <td>{tl(r.hourlyBilling)}</td><td>{tl(r.tripBilling)}</td><td className="font-semibold">{tl(r.totalBilling)}</td>
              <td className="font-semibold">{tl(r.driverCost)}</td><td>{tl(r.fuelAmount)}</td><td>{tl(r.expenseAmount)}</td>
              <td className={cx('font-bold', money(r.profit))}>{tl(r.profit)}</td>
            </tr>
          ))}
        </Table>
      )
    }}</Load>
  )
}

import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Printer } from 'lucide-react'
import { api } from '../../lib/api'
import { useLookups } from '../../lib/hooks'
import { dateTr, L, label, num, presetRange, timeShort, tl, type Range } from '../../lib/format'
import type { DriverStatement, MachineReportItem, PayrollSummary, SiteReportItem, SiteStatement } from '../../lib/types'
import { Button, Empty, ErrorBox, PageHeader, RangePicker, Select, Spinner, Stat, Table, Tabs } from '../../components/ui'
import { StatementView } from '../driver/DriverPages'
import { StatusBadges } from '../RecordsPages'

type Tab = 'payroll' | 'driver' | 'machines' | 'sites' | 'site'

export function ReportsPage() {
  const [tab, setTab] = useState<Tab>('payroll')
  const [range, setRange] = useState<Range>(presetRange('month'))
  return (
    <div>
      <PageHeader title="Raporlar" subtitle={`${dateTr(range.from)} – ${dateTr(range.to)}`}
        actions={<Button variant="secondary" onClick={() => window.print()}><Printer className="size-4" /> Yazdır</Button>} />
      <Tabs value={tab} onChange={setTab} items={[
        { value: 'payroll', label: 'Operatör hakedişleri' },
        { value: 'driver', label: 'Operatör ekstresi' },
        { value: 'machines', label: 'Makine kârlılık' },
        { value: 'sites', label: 'Şantiye kârlılık' },
        { value: 'site', label: 'Müşteri hakediş' },
      ]} />
      <div className="mb-4"><RangePicker value={range} onChange={setRange} presets={['week', 'month', 'lastMonth', 'last30', 'year']} /></div>
      {tab === 'payroll' && <Payroll range={range} onPick={() => setTab('driver')} />}
      {tab === 'driver' && <DriverStatementTab range={range} />}
      {tab === 'machines' && <Machines range={range} />}
      {tab === 'sites' && <Sites range={range} />}
      {tab === 'site' && <SiteStatementTab range={range} />}
    </div>
  )
}

function Payroll({ range }: { range: Range; onPick: () => void }) {
  const { data, isLoading, error } = useQuery({ queryKey: ['reports', 'payroll', range], queryFn: () => api.get<PayrollSummary>('/reports/payroll', { from: range.from, to: range.to }) })
  if (isLoading) return <Spinner />
  if (error) return <ErrorBox error={error} />
  const t = data!.total
  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
        <Stat label="Toplam hakediş" value={tl(t.totalEarned)} />
        <Stat label="Ödenen" value={tl(t.totalPaid)} />
        <Stat label="Kalan borç (operatörlere)" value={tl(t.closingBalance)} tone={t.closingBalance > 0 ? 'warn' : 'good'} />
        <Stat label="Toplam saat" value={num(t.hours)} sub={`${num(t.trips)} sefer`} />
      </div>
      {!data!.drivers.length ? <Empty text="Bu aralıkta veri yok." /> : (
        <Table head={['Operatör', 'Gün', 'Saat', 'FM', 'Devreden', 'Çalışma', 'Maaş', 'Masraf', 'Prim', 'Hakediş', 'Avans', 'Ödenen', 'Kalan', '']}
          foot={<tr><td>Toplam</td><td>{t.daysWorked}</td><td>{num(t.hours)}</td><td>{num(t.overtimeHours)}</td><td>{tl(t.openingBalance)}</td><td>{tl(t.workEarnings)}</td><td>{tl(t.salaryAccrual)}</td><td>{tl(t.reimbursable)}</td><td>{tl(t.bonus)}</td><td>{tl(t.totalEarned)}</td><td>{tl(t.advance)}</td><td>{tl(t.totalPaid)}</td><td>{tl(t.closingBalance)}</td><td /></tr>}>
          {data!.drivers.map((d) => (
            <tr key={d.driverId} className="tabular">
              <td className="font-medium">{d.driverName}<div className="text-xs font-normal text-stone-500">{label(L.employment, d.employmentType)}</div></td>
              <td>{d.daysWorked}</td><td>{num(d.hours)}</td><td>{num(d.overtimeHours)}</td><td>{tl(d.openingBalance)}</td>
              <td>{tl(d.workEarnings)}</td><td>{tl(d.salaryAccrual)}</td><td>{tl(d.reimbursable)}</td><td>{tl(d.bonus)}</td>
              <td className="font-semibold">{tl(d.totalEarned)}</td><td>{tl(d.advance)}</td><td>{tl(d.totalPaid)}</td>
              <td className={d.closingBalance > 0 ? 'font-bold text-amber-700' : 'font-bold'}>{tl(d.closingBalance)}</td>
              <td>{d.pendingRecords > 0 && <span className="text-xs text-amber-700">{d.pendingRecords} bekleyen</span>}</td>
            </tr>
          ))}
        </Table>
      )}
      <p className="text-xs text-stone-500">Hakediş = çalışma ücreti (kayıt anındaki tarifeyle) + aylık maaş tahakkuku + operatörün cebinden ödediği masraflar + prim. Kalan = devreden + hakediş − ödemeler.</p>
    </div>
  )
}

function DriverStatementTab({ range }: { range: Range }) {
  const { data: lk } = useLookups()
  const [driverId, setDriverId] = useState('')
  const q = useQuery({
    queryKey: ['reports', 'statement', driverId, range],
    queryFn: () => api.get<DriverStatement>('/reports/driver-statement', { driverId, from: range.from, to: range.to }),
    enabled: !!driverId,
  })
  return (
    <div className="space-y-4">
      <Select size="sm" className="max-w-sm" value={driverId} onChange={(e) => setDriverId(e.target.value)} placeholder="Operatör seçin" options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} />
      {!driverId ? <Empty text="Ekstresini görmek istediğiniz operatörü seçin." /> : q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : <StatementView s={q.data!} />}
    </div>
  )
}

function Machines({ range }: { range: Range }) {
  const { data, isLoading, error } = useQuery({ queryKey: ['reports', 'machines', range], queryFn: () => api.get<{ machines: MachineReportItem[] }>('/reports/machines', { from: range.from, to: range.to }) })
  if (isLoading) return <Spinner />
  if (error) return <ErrorBox error={error} />
  const rows = data!.machines
  if (!rows.length) return <Empty text="Makine yok." />
  return (
    <div className="space-y-2">
      <Table head={['Makine', 'Gün', 'Saat (girilen)', 'Saat (sayaç)', 'Sefer', 'Yakıt lt', 'lt/saat', 'Yakıt TL', 'Bakım', 'Kira', 'Toplam gider', 'Kâr', 'Bakıma']}>
        {rows.map((r) => {
          const gap = r.meterHours && r.workedHours ? r.workedHours - r.meterHours : 0
          return (
            <tr key={r.machineId} className="tabular">
              <td className="font-medium">{r.machineName}<div className="text-xs font-normal text-stone-500">{label(L.machineType, r.type)} · {label(L.ownership, r.ownership)}</div></td>
              <td>{r.workDays}</td><td>{num(r.workedHours)}</td>
              <td className={Math.abs(gap) > 1 ? 'font-semibold text-red-600' : ''} title={gap ? `Fark: ${num(gap)} sa` : undefined}>{num(r.meterHours)}</td>
              <td>{num(r.trips)}</td><td>{num(r.fuelLiters)}</td><td className="font-medium">{num(r.litersPerHour)}</td>
              <td>{tl(r.fuelAmount)}</td><td>{tl(r.maintenanceCost)}</td><td>{tl(r.rentalCost)}</td><td>{tl(r.totalCost)}</td>
              <td className={r.profit < 0 ? 'font-bold text-red-600' : 'font-bold text-emerald-700'}>{tl(r.profit)}</td>
              <td className={r.remainingToService != null && r.remainingToService <= 0 ? 'text-red-600' : ''}>{r.remainingToService != null ? num(r.remainingToService) : '—'}</td>
            </tr>
          )
        })}
      </Table>
      <p className="text-xs text-stone-500">lt/saat: makine başına saatlik yakıt tüketimi — normalden yüksekse yakıt kaçağı/hırsızlığı işareti olabilir. Girilen saat ile sayaç farkı kırmızı gösterilir. Kâr = fatura − (operatör ücreti + yakıt + bakım + kira).</p>
    </div>
  )
}

function Sites({ range }: { range: Range }) {
  const { data, isLoading, error } = useQuery({ queryKey: ['reports', 'sites', range], queryFn: () => api.get<{ sites: SiteReportItem[] }>('/reports/sites', { from: range.from, to: range.to }) })
  if (isLoading) return <Spinner />
  if (error) return <ErrorBox error={error} />
  const rows = data!.sites
  if (!rows.length) return <Empty text="Bu aralıkta şantiye verisi yok." />
  return (
    <Table head={['Şantiye', 'Müşteri', 'Gün', 'Saat', 'Sefer', 'm³', 'Saatlik fatura', 'Sefer faturası', 'Toplam fatura', 'Operatör', 'Yakıt', 'Masraf', 'Kâr']}>
      {rows.map((r) => (
        <tr key={r.siteId} className="tabular">
          <td className="font-medium">{r.siteName}</td><td>{r.customerName ?? '—'}</td><td>{r.workDays}</td><td>{num(r.hours)}</td><td>{num(r.trips)}</td><td>{num(r.volumeM3)}</td>
          <td>{tl(r.hourlyBilling)}</td><td>{tl(r.tripBilling)}</td><td className="font-semibold">{tl(r.totalBilling)}</td>
          <td>{tl(r.driverCost)}</td><td>{tl(r.fuelAmount)}</td><td>{tl(r.expenseAmount)}</td>
          <td className={r.profit < 0 ? 'font-bold text-red-600' : 'font-bold text-emerald-700'}>{tl(r.profit)}</td>
        </tr>
      ))}
    </Table>
  )
}

function SiteStatementTab({ range }: { range: Range }) {
  const { data: lk } = useLookups()
  const [siteId, setSiteId] = useState('')
  const [onlyApproved, setOnlyApproved] = useState(false)
  const q = useQuery({
    queryKey: ['reports', 'site', siteId, onlyApproved, range],
    queryFn: () => api.get<SiteStatement>('/reports/site-statement', { siteId, onlyApproved, from: range.from, to: range.to }),
    enabled: !!siteId,
  })
  const s = q.data
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <Select size="sm" className="max-w-sm" value={siteId} onChange={(e) => setSiteId(e.target.value)} placeholder="Şantiye seçin" options={(lk?.sites ?? []).map((x) => ({ value: x.id, label: x.name }))} />
        <label className="flex items-center gap-2 text-sm"><input type="checkbox" className="size-4 accent-olive-800" checked={onlyApproved} onChange={(e) => setOnlyApproved(e.target.checked)} /> Yalnızca onaylı kayıtlar</label>
      </div>
      {!siteId ? <Empty text="Müşteriye sunulacak hakediş dökümü için şantiye seçin." /> : q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : s && (
        <>
          <div className="rounded-[14px] bg-white p-4 ring-1 ring-stone-200">
            <div className="text-lg font-bold">{s.siteName}</div>
            <div className="text-sm text-stone-500">{s.customerName ?? 'Müşteri tanımsız'} · {dateTr(s.from)} – {dateTr(s.to)}</div>
            <div className="mt-3 grid grid-cols-2 gap-2 sm:grid-cols-4">
              <Stat label="Toplam saat" value={num(s.totalHours)} />
              <Stat label="Sefer" value={num(s.totalTrips)} sub={s.pricePerTrip ? `${tl(s.pricePerTrip)}/sefer` : undefined} />
              <Stat label="Saatlik iş" value={tl(s.hourlyBilling)} />
              <Stat label="Toplam hakediş" value={tl(s.totalBilling)} tone="good" />
            </div>
            {s.pendingRecords > 0 && <div className="mt-2 text-xs text-amber-700">{s.pendingRecords} kayıt henüz onaylanmadı.</div>}
          </div>
          {s.machineTotals.length > 0 && (
            <Table head={['Makine', 'Saat', 'Sefer', 'Tutar']}>
              {s.machineTotals.map((m) => <tr key={m.machineName} className="tabular"><td>{m.machineName}</td><td>{num(m.hours)}</td><td>{num(m.trips)}</td><td>{tl(m.billingAmount)}</td></tr>)}
            </Table>
          )}
          <Table head={['Tarih', 'Makine', 'Operatör', 'Saat aralığı', 'Saat', 'Sefer', 'm³', 'Birim', 'Tutar', '']}>
            {s.lines.map((l, i) => (
              <tr key={i} className="tabular">
                <td>{dateTr(l.date)}</td><td>{l.machineName ?? '—'}</td><td>{l.driverName}</td>
                <td>{l.startTime ? `${timeShort(l.startTime)}–${timeShort(l.endTime)}` : ''}</td>
                <td>{num(l.hours)}</td><td>{l.tripCount ?? ''}</td><td>{l.volumeM3 ?? ''}</td>
                <td>{l.billingHourlyRate ? tl(l.billingHourlyRate) : ''}</td><td>{tl(l.billingAmount)}</td>
                <td><StatusBadges status={l.status} isCorrected={false} alerts={0} /></td>
              </tr>
            ))}
          </Table>
        </>
      )}
    </div>
  )
}

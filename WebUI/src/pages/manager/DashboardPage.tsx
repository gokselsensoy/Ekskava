import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import { AlertTriangle, Wrench } from 'lucide-react'
import { api } from '../../lib/api'
import { dateTimeTr, dateTr, num, presetRange, tl, todayIso } from '../../lib/format'
import type { Dashboard, Overview } from '../../lib/types'
import { Card, ErrorBox, PageHeader, Spinner, Stat } from '../../components/ui'

export function DashboardPage() {
  const nav = useNavigate()
  const { data, isLoading, error } = useQuery({ queryKey: ['dashboard'], queryFn: () => api.get<Dashboard>('/dashboard'), refetchInterval: 60_000 })
  // Borç ve alacaklar bugüne kadarki toplamdır: raporun kapanış bakiyesi.
  const from = presetRange('month').from, to = todayIso()
  const { data: o } = useQuery({ queryKey: ['reports', 'overview', { from, to }], queryFn: () => api.get<Overview>('/reports/overview', { from, to }) })
  if (isLoading) return <Spinner />
  if (error) return <ErrorBox error={error} />
  const d = data!
  const t = d.todayTotals, m = d.monthTotals
  const unpriced = o?.unpricedWorkLogs ?? 0
  const pending = d.pendingWorkLogs + d.pendingFuelEntries + d.pendingExpenses
  const maxH = Math.max(1, ...d.last14Days.map((x) => x.hours))

  return (
    <div className="space-y-5">
      <PageHeader title="Panel" subtitle={`${new Date(d.today + 'T00:00:00').toLocaleDateString('tr-TR', { dateStyle: 'full' })}`} />

      {(pending > 0 || d.openAlerts > 0 || unpriced > 0) && (
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
          {d.pendingWorkLogs > 0 && <Stat label="Onay bekleyen puantaj" value={d.pendingWorkLogs} tone="warn" onClick={() => nav('/worklogs?status=Pending')} />}
          {d.pendingFuelEntries > 0 && <Stat label="Onay bekleyen yakıt" value={d.pendingFuelEntries} tone="warn" onClick={() => nav('/fuel?status=Pending')} />}
          {d.pendingExpenses > 0 && <Stat label="Onay bekleyen masraf" value={d.pendingExpenses} tone="warn" onClick={() => nav('/expenses?status=Pending')} />}
          {d.openAlerts > 0 && <Stat label="Açık uyarı" value={d.openAlerts} sub={d.criticalAlerts ? `${d.criticalAlerts} kritik` : undefined} tone="danger" onClick={() => nav('/alerts')} />}
          {unpriced > 0 && <Stat label="Fiyatsız puantaj" value={unpriced} sub="bu ay müşteri tutarı 0 ₺" tone="warn" onClick={() => nav('/worklogs?unpriced=1')} />}
        </div>
      )}

      {o && (
        <section>
          <h2 className="mb-2 text-sm font-semibold text-stone-600">Para durumu</h2>
          <div className="grid gap-2 sm:grid-cols-3">
            <Stat label="Müşterilerden alınacak" value={tl(o.customerReceivable)} sub="bugüne kadar kalan" onClick={() => nav('/reports?tab=customers')} />
            <Stat label="Operatörlere ödenecek" value={tl(o.driverOwed)} sub="bugüne kadar kalan" tone={o.driverOwed > 0 ? 'warn' : 'default'} onClick={() => nav('/settlements')} />
            <Stat label="Bu ay net kâr" value={tl(o.netProfit)} sub={`${tl(o.billing)} ciro − ${tl(o.totalCost)} gider`} tone={o.netProfit < 0 ? 'danger' : 'good'} onClick={() => nav('/reports')} />
          </div>
        </section>
      )}

      <section>
        <h2 className="mb-2 text-sm font-semibold text-stone-600">Bugün</h2>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
          <Stat label="Çalışma saati" value={num(t.hours)} sub={`${t.activeDrivers} operatör · ${t.workLogCount} kayıt`} />
          <Stat label="Sefer" value={num(t.trips)} />
          <Stat label="Yakıt" value={`${num(t.fuelLiters)} lt`} sub={tl(t.fuelAmount)} />
          <Stat label="Müşteri tutarı" value={tl(t.billingAmount)} />
        </div>
      </section>

      <section>
        <h2 className="mb-2 text-sm font-semibold text-stone-600">Bu ay</h2>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
          <Stat label="Çalışma saati" value={num(m.hours)} sub={`${m.activeDrivers} operatör`} />
          <Stat label="Sefer" value={num(m.trips)} />
          <Stat label="Yakıt" value={tl(m.fuelAmount)} sub={`${num(m.fuelLiters)} lt`} />
          <Stat label="Operatör ücreti" value={tl(m.driverCost)} />
          <Stat label="Masraf" value={tl(m.expenseAmount)} />
          <Stat label="Müşteri tutarı" value={tl(m.billingAmount)} />
        </div>
      </section>

      <div className="grid gap-4 lg:grid-cols-2">
        <Card>
          <div className="mb-3 font-semibold">Son 14 gün çalışma saati</div>
          <div className="flex h-36 items-end gap-1">
            {d.last14Days.map((x) => (
              <div key={x.date} className="group flex h-full flex-1 flex-col items-center justify-end gap-1" title={`${dateTr(x.date)}: ${num(x.hours)} sa, ${num(x.fuelLiters)} lt`}>
                <div className="tabular text-[10px] text-stone-500 opacity-0 group-hover:opacity-100">{num(x.hours)}</div>
                <div className="w-full rounded-t-md bg-gold" style={{ height: `${(x.hours / maxH) * 100}%`, minHeight: x.hours ? 3 : 0 }} />
                <div className="text-[10px] text-stone-400">{x.date.slice(8)}</div>
              </div>
            ))}
          </div>
        </Card>

        <Card>
          <div className="mb-2 font-semibold">Bugün puantaj girmeyen operatörler</div>
          {d.driversWithoutLogToday.length === 0 ? <div className="text-sm text-stone-500">Herkes girmiş 👍</div> : (
            <ul className="divide-y divide-stone-100">
              {d.driversWithoutLogToday.map((x) => (
                <li key={x.driverId} className="flex items-center justify-between py-2 text-sm">
                  <span>{x.fullName}</span>
                </li>
              ))}
            </ul>
          )}
        </Card>

        {d.serviceDueMachines.length > 0 && (
          <Card>
            <div className="mb-2 flex items-center gap-2 font-semibold"><Wrench className="size-4" /> Bakımı yaklaşan makineler</div>
            <ul className="divide-y divide-stone-100">
              {d.serviceDueMachines.map((x) => (
                <li key={x.machineId} className="flex justify-between py-2 text-sm">
                  <span>{x.name}</span>
                  <span className={x.remaining <= 0 ? 'font-semibold text-red-600' : 'text-amber-700'}>
                    {x.remaining <= 0 ? `${num(-x.remaining)} sa geçti` : `${num(x.remaining)} sa kaldı`}
                  </span>
                </li>
              ))}
            </ul>
          </Card>
        )}

        <Card>
          <div className="mb-2 flex items-center justify-between font-semibold">Son uyarılar <Link to="/alerts" className="text-sm font-semibold text-brand-600">Tümünü gör</Link></div>
          {d.recentAlerts.length === 0 ? <div className="text-sm text-stone-500">Açık uyarı yok.</div> : (
            <ul className="space-y-2">
              {d.recentAlerts.map((a) => (
                <li key={a.id} className="flex gap-2 text-sm">
                  <AlertTriangle className={`mt-0.5 size-4 shrink-0 ${a.severity === 'Critical' ? 'text-red-600' : 'text-amber-500'}`} />
                  <div><div className="font-medium">{a.title}</div><div className="text-stone-600">{a.message}</div><div className="text-xs text-stone-400">{dateTimeTr(a.createdAt)}</div></div>
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>
    </div>
  )
}

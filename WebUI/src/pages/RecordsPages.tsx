import { useState, type ReactNode } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { AlertTriangle, Banknote, Check, CheckCheck, Pencil, Plus, Trash2 } from 'lucide-react'
import { api } from '../lib/api'
import { useAuth } from '../lib/auth'
import { useAction, useLookups } from '../lib/hooks'
import { dateTr, hours, L, label, num, presetRange, timeShort, tl, weekdayTr, type Range } from '../lib/format'
import type { Expense, ExpenseSummary, FuelEntry, FuelSummary, PagedWithSummary, RecordType, WorkLog, WorkLogSummary } from '../lib/types'
import { Badge, Button, Card, confirmAction, cx, Empty, ErrorBox, PageHeader, Pager, RangePicker, Select, Sheet, Spinner, Stat } from '../components/ui'
import { ExpenseForm, FuelForm, WorkLogForm, type FormMode } from '../components/RecordForms'
import { DetailRow, RevisionHistory } from '../components/RecordDetail'

/* ---------- ortak filtre durumu ---------- */
interface Filters extends Range { driverId: string; machineId: string; siteId: string; status: string; paid: string; onlyCorrected: boolean; onlyWithOpenAlerts: boolean }

function useFilters() {
  const [sp] = useSearchParams()
  const [f, setF] = useState<Filters>(() => ({
    ...presetRange('month'),
    driverId: sp.get('driverId') ?? '', machineId: sp.get('machineId') ?? '', siteId: sp.get('siteId') ?? '',
    status: sp.get('status') ?? '', paid: sp.get('paid') ?? '', onlyCorrected: false, onlyWithOpenAlerts: sp.get('alerts') === '1',
  }))
  const [page, setPage] = useState(1)
  const update = (p: Partial<Filters>) => { setF((s) => ({ ...s, ...p })); setPage(1) }
  return { f, update, page, setPage }
}

function FilterBar({ f, update, showAlertsToggle = true, unpaidLabel = 'Operatöre ödenecek' }: { f: Filters; update: (p: Partial<Filters>) => void; showAlertsToggle?: boolean; unpaidLabel?: string }) {
  const { isManager } = useAuth()
  const { data: lk } = useLookups()
  return (
    <div className="mb-4 space-y-2">
      <RangePicker value={f} onChange={update} presets={['today', 'week', 'month', 'lastMonth']} />
      <div className="grid grid-cols-2 gap-2 sm:flex sm:flex-wrap">
        {isManager && (
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={f.driverId} onChange={(e) => update({ driverId: e.target.value })} placeholder="Tüm operatörler"
            options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} />
        )}
        <Select size="sm" className="sm:w-auto sm:min-w-44" value={f.machineId} onChange={(e) => update({ machineId: e.target.value })} placeholder="Tüm makineler"
          options={(lk?.machines ?? []).map((m) => ({ value: m.id, label: m.name }))} />
        <Select size="sm" className="sm:w-auto sm:min-w-44" value={f.siteId} onChange={(e) => update({ siteId: e.target.value })} placeholder="Tüm şantiyeler"
          options={(lk?.sites ?? []).map((s) => ({ value: s.id, label: s.name }))} />
        <Select size="sm" className="sm:w-auto sm:min-w-44" value={f.status} onChange={(e) => update({ status: e.target.value })} placeholder="Tüm durumlar"
          options={[{ value: 'Pending', label: 'Onay bekleyen' }, { value: 'Approved', label: 'Onaylı' }]} />
        {isManager && (
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={f.paid} onChange={(e) => update({ paid: e.target.value })} placeholder="Ödendi / ödenmedi"
            options={[{ value: 'false', label: unpaidLabel }, { value: 'true', label: 'Operatöre ödendi' }]} />
        )}
        {showAlertsToggle && isManager && (
          <>
            <Chip active={f.onlyWithOpenAlerts} onClick={() => update({ onlyWithOpenAlerts: !f.onlyWithOpenAlerts })}>Uyarılı</Chip>
            <Chip active={f.onlyCorrected} onClick={() => update({ onlyCorrected: !f.onlyCorrected })}>Düzeltilmiş</Chip>
          </>
        )}
      </div>
    </div>
  )
}
const Chip = ({ active, onClick, children }: { active: boolean; onClick: () => void; children: ReactNode }) => (
  <button onClick={onClick} className={cx('h-10 rounded-xl px-3.5 text-[13.5px] font-semibold ring-1', active ? 'bg-olive-800 font-semibold text-cream ring-olive-800' : 'bg-white ring-stone-300')}>{children}</button>
)

export function StatusBadges({ status, isCorrected, alerts, isPaid }: { status: string; isCorrected: boolean; alerts: number; isPaid?: boolean | null }) {
  return (
    <div className="flex flex-wrap gap-1">
      <Badge tone={status === 'Approved' ? 'green' : 'amber'}>{status === 'Approved' ? <Check className="size-3" /> : null}{label(L.status, status)}</Badge>
      {isPaid != null && <Badge tone={isPaid ? 'green' : 'gray'}>{isPaid ? <><Banknote className="size-3" />Ödendi</> : 'Ödenmedi'}</Badge>}
      {isCorrected && <Badge tone="blue">Düzeltildi</Badge>}
      {alerts > 0 && <Badge tone="red"><AlertTriangle className="size-3" />{alerts}</Badge>}
    </div>
  )
}

/** Toplu onay çubuğu + seçim yönetimi */
function useSelection() {
  const [sel, setSel] = useState<Set<string>>(new Set())
  const toggle = (id: string) => setSel((s) => { const n = new Set(s); if (n.has(id)) n.delete(id); else n.add(id); return n })
  return { sel, toggle, clear: () => setSel(new Set()), setAll: (ids: string[]) => setSel(new Set(ids)) }
}
function ApproveBar({ type, sel, clear }: { type: RecordType; sel: Set<string>; clear: () => void }) {
  const approve = useAction((ids: string[]) => api.post<number>('/records/approve', { recordType: type, ids, approve: true }), {
    success: 'Onaylandı', invalidate: ['worklogs', 'fuel', 'expenses', 'dashboard', 'reports'], onSuccess: clear,
  })
  if (!sel.size) return null
  return (
    <div className="fixed inset-x-0 bottom-20 z-30 flex justify-center px-3 lg:bottom-6">
      <div className="flex items-center gap-3 rounded-full bg-olive-900 px-4 py-2 text-cream shadow-xl ring-1 ring-brand-400/30">
        <span className="text-sm">{sel.size} kayıt seçildi</span>
        <Button size="sm" variant="success" loading={approve.isPending} onClick={() => approve.mutate([...sel])}><CheckCheck className="size-4" /> Onayla</Button>
        <button className="text-sm text-stone-300" onClick={clear}>Vazgeç</button>
      </div>
    </div>
  )
}

function SelectBox({ checked, onChange }: { checked: boolean; onChange: () => void }) {
  return (
    <input type="checkbox" checked={checked} onChange={onChange} onClick={(e) => e.stopPropagation()}
      className="size-5 shrink-0 accent-olive-800" aria-label="Seç" />
  )
}

/** Detay penceresinin alt butonları */
function DetailActions({ type, status, isPaid, onEdit, onClose, id }: { type: RecordType; status: string; isPaid?: boolean | null; onEdit: (m: FormMode) => void; onClose: () => void; id: string }) {
  const { isManager } = useAuth()
  const inv = ['worklogs', 'fuel', 'expenses', 'dashboard', 'driver-dashboard', 'reports', 'alerts']
  const approve = useAction((approve: boolean) => api.post('/records/approve', { recordType: type, ids: [id], approve }), { success: 'Güncellendi', invalidate: inv, onSuccess: onClose })
  const del = useAction(() => api.del(`/records/${type}/${id}`), { success: 'Silindi', invalidate: inv, onSuccess: onClose })
  const canDriverEdit = !isManager && status === 'Pending'
  if (isPaid) return <p className="text-[13px] text-stone-500">Ödemesi yapılmış kayıt değiştirilemez.{isManager && ' Düzeltmek için önce Hesap kapatma → Yapılan ödemeler bölümünden ödemeyi geri alın.'}</p>
  return (
    <div className="flex flex-wrap gap-2">
      {isManager && <Button className="flex-1" variant="secondary" onClick={() => onEdit('correct')}><Pencil className="size-4" /> Düzelt</Button>}
      {isManager && status === 'Pending' && <Button className="flex-1" variant="success" loading={approve.isPending} onClick={() => approve.mutate(true)}><Check className="size-4" /> Onayla</Button>}
      {isManager && status === 'Approved' && <Button className="flex-1" variant="ghost" loading={approve.isPending} onClick={() => approve.mutate(false)}>Onayı kaldır</Button>}
      {canDriverEdit && <Button className="flex-1" variant="secondary" onClick={() => onEdit('edit')}><Pencil className="size-4" /> Düzenle</Button>}
      {(isManager || canDriverEdit) && (
        <Button variant="ghost" className="text-red-600" loading={del.isPending} onClick={() => confirmAction('Kayıt silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>
      )}
    </div>
  )
}

/* ====================== PUANTAJ ====================== */
export function WorkLogsPage({ title = 'Puantaj' }: { title?: string }) {
  const { isManager, user } = useAuth()
  const { f, update, page, setPage } = useFilters()
  const selection = useSelection()
  const [detail, setDetail] = useState<WorkLog | null>(null)
  const [form, setForm] = useState<{ mode: FormMode; record?: WorkLog } | null>(null)
  const showMoney = isManager || user?.showEarningsToDrivers

  const q = useQuery({
    queryKey: ['worklogs', f, page],
    queryFn: () => api.get<PagedWithSummary<WorkLog, WorkLogSummary>>('/worklogs', {
      startDate: f.from, endDate: f.to, driverId: f.driverId, machineId: f.machineId, siteId: f.siteId, status: f.status, paid: f.paid,
      onlyCorrected: f.onlyCorrected, onlyWithOpenAlerts: f.onlyWithOpenAlerts, pageNumber: page, pageSize: 50,
    }),
    placeholderData: keepPreviousData,
  })
  const s = q.data?.summary
  const items = q.data?.page.items ?? []

  return (
    <div>
      <PageHeader title={title} subtitle={`${dateTr(f.from)} – ${dateTr(f.to)}`}
        actions={<Button onClick={() => setForm({ mode: 'create' })}><Plus className="size-4" /> Puantaj gir</Button>} />
      <FilterBar f={f} update={update} />
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
          <Stat label="Toplam saat" value={num(s.totalHours)} sub={`${s.dayCount} gün · ${s.count} kayıt`} />
          <Stat label="Fazla mesai" value={num(s.overtimeHours)} />
          <Stat label="Sefer" value={num(s.trips)} sub={s.volumeM3 ? `${num(s.volumeM3)} m³` : undefined} />
          {showMoney && <Stat label="Operatör ücreti" value={tl(s.driverCost)} sub={s.unpaidCost ? `${tl(s.unpaidCost)} ödenmedi` : s.driverCost ? 'tamamı ödendi' : undefined} />}
          {isManager && <Stat label="Fatura (müşteri)" value={tl(s.billingAmount)} />}
          <Stat label="Onay bekleyen" value={s.pendingCount} tone={s.pendingCount ? 'warn' : 'default'} onClick={() => update({ status: 'Pending' })} />
        </div>
      )}
      {isManager && items.some((i) => i.status === 'Pending') && (
        <div className="mb-2 text-right">
          <button className="text-sm font-semibold text-brand-600" onClick={() => selection.setAll(items.filter((i) => i.status === 'Pending').map((i) => i.id))}>Bekleyenlerin tümünü seç</button>
        </div>
      )}
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !items.length ? <Empty text="Bu aralıkta puantaj yok." /> : (
        <div className="space-y-2">
          {items.map((w) => (
            <Card key={w.id} onClick={() => setDetail(w)} className="p-3">
              <div className="flex items-start gap-3">
                {isManager && w.status === 'Pending' && <SelectBox checked={selection.sel.has(w.id)} onChange={() => selection.toggle(w.id)} />}
                <div className="w-12 shrink-0 text-center">
                  <div className="text-xs text-stone-500">{weekdayTr(w.workDate)}</div>
                  <div className="text-lg font-bold leading-tight">{w.workDate.slice(8, 10)}</div>
                  <div className="text-xs text-stone-500">{dateTr(w.workDate, false).split(' ')[1]}</div>
                </div>
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-baseline justify-between gap-x-2">
                    <div className="truncate font-semibold">{isManager ? w.driverName : w.machineName ?? '—'}</div>
                    <div className="tabular text-lg font-bold">{num(w.workedHours)} <span className="text-sm font-normal text-stone-500">sa</span></div>
                  </div>
                  <div className="truncate text-sm text-stone-600">
                    {[isManager ? w.machineName : null, w.siteName, w.tripCount ? `${w.tripCount} sefer` : null, w.startTime ? `${timeShort(w.startTime)}–${timeShort(w.endTime)}` : null].filter(Boolean).join(' · ')}
                  </div>
                  <div className="mt-1 flex flex-wrap items-center justify-between gap-2">
                    <StatusBadges status={w.status} isCorrected={w.isCorrected} alerts={w.openAlertCount} isPaid={w.isPaid} />
                    {showMoney && w.driverCost != null && <span className="tabular text-sm text-stone-600">{tl(w.driverCost)}</span>}
                  </div>
                </div>
              </div>
            </Card>
          ))}
          <Pager page={page} totalPages={q.data!.page.totalPages} total={q.data!.page.totalCount} onChange={setPage} />
        </div>
      )}
      <ApproveBar type="WorkLog" sel={selection.sel} clear={selection.clear} />

      {detail && (
        <Sheet open onClose={() => setDetail(null)} title={`${detail.driverName} · ${dateTr(detail.workDate)}`} noCancel
          footer={<DetailActions type="WorkLog" id={detail.id} status={detail.status} isPaid={detail.isPaid} onClose={() => setDetail(null)} onEdit={(mode) => { setForm({ mode, record: detail }); setDetail(null) }} />}>
          <StatusBadges status={detail.status} isCorrected={detail.isCorrected} alerts={detail.openAlertCount} isPaid={detail.isPaid} />
          <div className="mt-3 rounded-[14px] bg-white px-3 ring-1 ring-stone-200">
            <DetailRow label="Makine" value={detail.machineName ?? '—'} />
            <DetailRow label="Şantiye" value={detail.siteName ?? '—'} />
            {detail.startTime && <DetailRow label="Saat aralığı" value={`${timeShort(detail.startTime)} – ${timeShort(detail.endTime)} (mola ${detail.breakMinutes} dk)`} />}
            <DetailRow label="Çalışma" value={hours(detail.workedHours)} />
            {detail.reportedWorkedHours !== detail.workedHours && <DetailRow label="İlk bildirilen" value={<span className="text-red-600 line-through">{hours(detail.reportedWorkedHours)}</span>} />}
            {detail.overtimeHours > 0 && <DetailRow label="Fazla mesai" value={hours(detail.overtimeHours)} />}
            {(detail.meterStart != null || detail.meterEnd != null) && (
              <DetailRow label="Sayaç" value={`${num(detail.meterStart)} → ${num(detail.meterEnd)} (${num(detail.meterEnd != null && detail.meterStart != null ? detail.meterEnd - detail.meterStart : null)})`} />
            )}
            {detail.tripCount != null && <DetailRow label="Sefer" value={detail.tripCount} />}
            {detail.volumeM3 != null && <DetailRow label="Hacim" value={`${num(detail.volumeM3)} m³`} />}
            {showMoney && <DetailRow label="Ücret tarifesi" value={detail.payRate != null ? `${tl(detail.payRate)} ${L.payUnit[detail.payType]}` : 'Tanımsız'} />}
            {showMoney && <DetailRow label="Operatör ücreti" value={tl(detail.driverCost)} />}
            {isManager && <DetailRow label="Fatura" value={detail.billingAmount != null ? `${tl(detail.billingAmount)} (${tl(detail.billingHourlyRate)}/sa)` : '—'} />}
            {detail.notes && <DetailRow label="Not" value={detail.notes} />}
          </div>
          <RevisionHistory type="WorkLog" id={detail.id} />
        </Sheet>
      )}
      {form && <WorkLogForm open onClose={() => setForm(null)} mode={form.mode} record={form.record} />}
    </div>
  )
}

/* ====================== YAKIT ====================== */
export function FuelPage({ title = 'Yakıt' }: { title?: string }) {
  const { isManager } = useAuth()
  const { f, update, page, setPage } = useFilters()
  const selection = useSelection()
  const [detail, setDetail] = useState<FuelEntry | null>(null)
  const [form, setForm] = useState<{ mode: FormMode; record?: FuelEntry } | null>(null)

  const q = useQuery({
    queryKey: ['fuel', f, page],
    queryFn: () => api.get<PagedWithSummary<FuelEntry, FuelSummary>>('/fuelentries', {
      startDate: f.from, endDate: f.to, driverId: f.driverId, machineId: f.machineId, siteId: f.siteId, status: f.status, paid: f.paid,
      onlyCorrected: f.onlyCorrected, onlyWithOpenAlerts: f.onlyWithOpenAlerts, pageNumber: page, pageSize: 50,
    }),
    placeholderData: keepPreviousData,
  })
  const s = q.data?.summary
  const items = q.data?.page.items ?? []

  return (
    <div>
      <PageHeader title={title} subtitle={`${dateTr(f.from)} – ${dateTr(f.to)}`} actions={<Button onClick={() => setForm({ mode: 'create' })}><Plus className="size-4" /> Yakıt gir</Button>} />
      <FilterBar f={f} update={update} />
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-5">
          <Stat label="Toplam litre" value={num(s.totalLiters)} sub={`${s.count} alım`} />
          <Stat label="Toplam tutar" value={tl(s.totalAmount)} />
          <Stat label="Ort. litre fiyatı" value={tl(s.averageUnitPrice)} />
          <Stat label="Operatör cebinden" value={tl(s.paidByDriverAmount)} />
          <Stat label="Onay bekleyen" value={s.pendingCount} tone={s.pendingCount ? 'warn' : 'default'} onClick={() => update({ status: 'Pending' })} />
        </div>
      )}
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !items.length ? <Empty text="Bu aralıkta yakıt kaydı yok." /> : (
        <div className="space-y-2">
          {items.map((x) => (
            <Card key={x.id} onClick={() => setDetail(x)} className="p-3">
              <div className="flex items-start gap-3">
                {isManager && x.status === 'Pending' && <SelectBox checked={selection.sel.has(x.id)} onChange={() => selection.toggle(x.id)} />}
                <div className="min-w-0 flex-1">
                  <div className="flex items-baseline justify-between gap-2">
                    <div className="truncate font-semibold">{x.machineName}</div>
                    <div className="tabular font-bold">{tl(x.totalAmount)}</div>
                  </div>
                  <div className="truncate text-sm text-stone-600">
                    {[dateTr(x.date), isManager ? x.driverName : null, `${num(x.liters)} lt × ${tl(x.unitPrice)}`, label(L.paymentMethod, x.paymentMethod)].filter(Boolean).join(' · ')}
                  </div>
                  <div className="mt-1"><StatusBadges status={x.status} isCorrected={x.isCorrected} alerts={x.openAlertCount} isPaid={x.isPaid} /></div>
                </div>
              </div>
            </Card>
          ))}
          <Pager page={page} totalPages={q.data!.page.totalPages} total={q.data!.page.totalCount} onChange={setPage} />
        </div>
      )}
      <ApproveBar type="FuelEntry" sel={selection.sel} clear={selection.clear} />
      {detail && (
        <Sheet open onClose={() => setDetail(null)} title={`Yakıt · ${dateTr(detail.date)}`} noCancel
          footer={<DetailActions type="FuelEntry" id={detail.id} status={detail.status} isPaid={detail.isPaid} onClose={() => setDetail(null)} onEdit={(mode) => { setForm({ mode, record: detail }); setDetail(null) }} />}>
          <StatusBadges status={detail.status} isCorrected={detail.isCorrected} alerts={detail.openAlertCount} isPaid={detail.isPaid} />
          <div className="mt-3 rounded-[14px] bg-white px-3 ring-1 ring-stone-200">
            <DetailRow label="Operatör" value={detail.driverName ?? 'Şirket'} />
            <DetailRow label="Makine" value={detail.machineName} />
            <DetailRow label="Yakıt" value={`${label(L.fuelType, detail.fuelType)} · ${num(detail.liters)} lt`} />
            <DetailRow label="Litre fiyatı" value={tl(detail.unitPrice)} />
            <DetailRow label="Tutar" value={tl(detail.totalAmount)} />
            {(detail.reportedLiters !== detail.liters || detail.reportedTotalAmount !== detail.totalAmount) && (
              <DetailRow label="İlk bildirilen" value={<span className="text-red-600 line-through">{num(detail.reportedLiters)} lt / {tl(detail.reportedTotalAmount)}</span>} />
            )}
            <DetailRow label="Ödeme" value={label(L.paymentMethod, detail.paymentMethod)} />
            {detail.meterReading != null && <DetailRow label="Sayaç" value={num(detail.meterReading)} />}
            {detail.station && <DetailRow label="İstasyon" value={detail.station} />}
            {detail.receiptNumber && <DetailRow label="Fiş no" value={detail.receiptNumber} />}
            {detail.siteName && <DetailRow label="Şantiye" value={detail.siteName} />}
            {detail.notes && <DetailRow label="Not" value={detail.notes} />}
          </div>
          <RevisionHistory type="FuelEntry" id={detail.id} />
        </Sheet>
      )}
      {form && <FuelForm open onClose={() => setForm(null)} mode={form.mode} record={form.record} />}
    </div>
  )
}

/* ====================== MASRAF ====================== */
export function ExpensesPage({ title = 'Masraflar' }: { title?: string }) {
  const { isManager } = useAuth()
  const { f, update, page, setPage } = useFilters()
  const selection = useSelection()
  const [detail, setDetail] = useState<Expense | null>(null)
  const [form, setForm] = useState<{ mode: FormMode; record?: Expense } | null>(null)

  const q = useQuery({
    queryKey: ['expenses', f, page],
    queryFn: () => api.get<PagedWithSummary<Expense, ExpenseSummary>>('/expenses', {
      startDate: f.from, endDate: f.to, driverId: f.driverId, machineId: f.machineId, siteId: f.siteId, status: f.status, paid: f.paid, pageNumber: page, pageSize: 50,
    }),
    placeholderData: keepPreviousData,
  })
  const s = q.data?.summary
  const items = q.data?.page.items ?? []

  return (
    <div>
      <PageHeader title={title} subtitle={`${dateTr(f.from)} – ${dateTr(f.to)}`} actions={<Button onClick={() => setForm({ mode: 'create' })}><Plus className="size-4" /> Masraf gir</Button>} />
      <FilterBar f={f} update={update} showAlertsToggle={false} />
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-4">
          <Stat label="Toplam" value={tl(s.totalAmount)} sub={`${s.count} kayıt`} />
          <Stat label="Operatör cebinden" value={tl(s.paidByDriverAmount)} />
          <Stat label="Onay bekleyen" value={s.pendingCount} tone={s.pendingCount ? 'warn' : 'default'} onClick={() => update({ status: 'Pending' })} />
        </div>
      )}
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !items.length ? <Empty text="Bu aralıkta masraf yok." /> : (
        <div className="space-y-2">
          {items.map((x) => (
            <Card key={x.id} onClick={() => setDetail(x)} className="p-3">
              <div className="flex items-start gap-3">
                {isManager && x.status === 'Pending' && <SelectBox checked={selection.sel.has(x.id)} onChange={() => selection.toggle(x.id)} />}
                <div className="min-w-0 flex-1">
                  <div className="flex items-baseline justify-between gap-2">
                    <div className="truncate font-semibold">{label(L.expenseCategory, x.category)}</div>
                    <div className="tabular font-bold">{tl(x.amount)}</div>
                  </div>
                  <div className="truncate text-sm text-stone-600">
                    {[dateTr(x.date), x.driverName, x.machineName, x.siteName, x.description].filter(Boolean).join(' · ')}
                  </div>
                  <div className="mt-1"><StatusBadges status={x.status} isCorrected={x.isCorrected} alerts={x.openAlertCount} isPaid={x.isPaid} /></div>
                </div>
              </div>
            </Card>
          ))}
          <Pager page={page} totalPages={q.data!.page.totalPages} total={q.data!.page.totalCount} onChange={setPage} />
        </div>
      )}
      <ApproveBar type="Expense" sel={selection.sel} clear={selection.clear} />
      {detail && (
        <Sheet open onClose={() => setDetail(null)} title={`Masraf · ${dateTr(detail.date)}`} noCancel
          footer={<DetailActions type="Expense" id={detail.id} status={detail.status} isPaid={detail.isPaid} onClose={() => setDetail(null)} onEdit={(mode) => { setForm({ mode, record: detail }); setDetail(null) }} />}>
          <StatusBadges status={detail.status} isCorrected={detail.isCorrected} alerts={detail.openAlertCount} isPaid={detail.isPaid} />
          <div className="mt-3 rounded-[14px] bg-white px-3 ring-1 ring-stone-200">
            <DetailRow label="Tür" value={label(L.expenseCategory, detail.category)} />
            <DetailRow label="Tutar" value={tl(detail.amount)} />
            {detail.reportedAmount !== detail.amount && <DetailRow label="İlk bildirilen" value={<span className="text-red-600 line-through">{tl(detail.reportedAmount)}</span>} />}
            <DetailRow label="Ödeme" value={label(L.paymentMethod, detail.paymentMethod)} />
            <DetailRow label="Operatör" value={detail.driverName ?? 'Şirket'} />
            {detail.machineName && <DetailRow label="Makine" value={detail.machineName} />}
            {detail.siteName && <DetailRow label="Şantiye" value={detail.siteName} />}
            {detail.description && <DetailRow label="Açıklama" value={detail.description} />}
          </div>
          <RevisionHistory type="Expense" id={detail.id} />
        </Sheet>
      )}
      {form && <ExpenseForm open onClose={() => setForm(null)} mode={form.mode} record={form.record} />}
    </div>
  )
}

import { useState, type ReactNode } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { AlertTriangle, Banknote, Check, CheckCheck, Pencil, Plus, SlidersHorizontal, Trash2 } from 'lucide-react'
import { api } from '../lib/api'
import { useAuth } from '../lib/auth'
import { useAction, useLookups } from '../lib/hooks'
import { CustomNote } from '../components/CustomAmount'
import { dateTr, hours, L, label, num, presetRange, timeShort, tl, unitPrice, weekdayTr, workQuantity, type Range } from '../lib/format'
import type { Expense, ExpenseSummary, FuelEntry, FuelSummary, PagedWithSummary, RecordType, WorkLog, WorkLogPayment, WorkLogSummary } from '../lib/types'
import { Badge, Button, Card, confirmAction, cx, Empty, ErrorBox, PageHeader, Pager, RangePicker, Select, Sheet, Spinner, Stat } from '../components/ui'
import { ExpenseForm, FuelForm, WorkLogForm, type FormMode } from '../components/RecordForms'
import { PaymentForm } from '../components/PaymentForm'
import { DetailRow, RevisionHistory } from '../components/RecordDetail'

/* ---------- ortak filtre durumu ---------- */
interface Filters extends Range { driverId: string; machineId: string; siteId: string; status: string; paid: string; paymentMethod: string; onlyCorrected: boolean; onlyWithOpenAlerts: boolean; onlyUnpriced: boolean }

function useFilters() {
  const [sp] = useSearchParams()
  const [f, setF] = useState<Filters>(() => ({
    ...presetRange('month'),
    driverId: sp.get('driverId') ?? '', machineId: sp.get('machineId') ?? '', siteId: sp.get('siteId') ?? '',
    status: sp.get('status') ?? '', paid: sp.get('paid') ?? '', paymentMethod: '', onlyCorrected: false, onlyWithOpenAlerts: sp.get('alerts') === '1', onlyUnpriced: sp.get('unpriced') === '1',
  }))
  const [page, setPage] = useState(1)
  const update = (p: Partial<Filters>) => { setF((s) => ({ ...s, ...p })); setPage(1) }
  return { f, update, page, setPage }
}

function FilterBar({ f, update, showAlertsToggle = true, showMethod, showUnpriced, unpaidLabel = 'Operatöre ödenecek' }: { f: Filters; update: (p: Partial<Filters>) => void; showAlertsToggle?: boolean; showMethod?: boolean; showUnpriced?: boolean; unpaidLabel?: string }) {
  const { isManager } = useAuth()
  const { data: lk } = useLookups()
  const [open, setOpen] = useState(false)
  const active = [f.driverId, f.machineId, f.siteId, f.status, f.paid, f.paymentMethod, f.onlyWithOpenAlerts, f.onlyCorrected, f.onlyUnpriced].filter(Boolean).length
  return (
    <div className="mb-4 space-y-2">
      <RangePicker value={f} onChange={update} presets={['today', 'week', 'month', 'lastMonth']} />
      {/* Telefonda filtreler kapalı gelir ki kayıtlar aşağı itilmesin. */}
      <div className="flex gap-2 sm:hidden">
        <button type="button" aria-expanded={open} onClick={() => setOpen(!open)} className={cx('flex h-10 flex-1 items-center justify-center gap-2 rounded-xl text-[13.5px] font-semibold ring-1', active ? 'bg-olive-800 text-cream ring-olive-800' : 'bg-white ring-stone-300')}>
          <SlidersHorizontal className="size-4" /> {open ? 'Filtreleri gizle' : 'Filtrele'}{active > 0 && <span className="rounded-full bg-gold px-1.5 text-xs font-bold text-stone-900">{active}</span>}
        </button>
        {active > 0 && <button type="button" onClick={() => update(NO_FILTER)} className="h-10 rounded-xl bg-white px-4 text-[13.5px] font-semibold ring-1 ring-stone-300">Temizle</button>}
      </div>
      <div className={cx('grid-cols-2 gap-2 sm:flex sm:flex-wrap', open ? 'grid' : 'hidden')}>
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
        {showMethod && (
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={f.paymentMethod} onChange={(e) => update({ paymentMethod: e.target.value })} placeholder="Kim ödedi: hepsi"
            options={Object.entries(L.paymentMethod).map(([value, text]) => ({ value, label: text }))} />
        )}
        {showAlertsToggle && isManager && (
          <>
            <Chip active={f.onlyWithOpenAlerts} onClick={() => update({ onlyWithOpenAlerts: !f.onlyWithOpenAlerts })}>Uyarılı</Chip>
            <Chip active={f.onlyCorrected} onClick={() => update({ onlyCorrected: !f.onlyCorrected })}>Düzeltilmiş</Chip>
            {showUnpriced && <Chip active={f.onlyUnpriced} onClick={() => update({ onlyUnpriced: !f.onlyUnpriced })}>Fiyatsız</Chip>}
          </>
        )}
        {active > 0 && <button type="button" onClick={() => update(NO_FILTER)} className="hidden h-10 px-2 text-[13.5px] font-semibold text-brand-600 sm:block">Filtreleri temizle</button>}
      </div>
    </div>
  )
}
const NO_FILTER: Partial<Filters> = { driverId: '', machineId: '', siteId: '', status: '', paid: '', paymentMethod: '', onlyCorrected: false, onlyWithOpenAlerts: false, onlyUnpriced: false }
const Chip = ({ active, onClick, children }: { active: boolean; onClick: () => void; children: ReactNode }) => (
  <button onClick={onClick} className={cx('h-10 rounded-xl px-3.5 text-[13.5px] font-semibold ring-1', active ? 'bg-olive-800 font-semibold text-cream ring-olive-800' : 'bg-white ring-stone-300')}>{children}</button>
)

/** Ödeme etiketi operatöre yapılan ödemeyi anlatır; yönetici müşteri ödemesiyle karıştırmasın diye açık yazılır. */
export function StatusBadges({ status, isCorrected, alerts, isPaid, partial, short }: { status: string; isCorrected: boolean; alerts: number; isPaid?: boolean | null; partial?: boolean; short?: boolean }) {
  const { isManager } = useAuth()
  const [paidText, partialText, unpaidText] = isManager && !short ? ['Operatöre ödendi', 'Operatöre kısmen ödendi', 'Operatöre ödenmedi'] : ['Ödendi', 'Kısmen ödendi', 'Ödenmedi']
  return (
    <div className="flex flex-wrap gap-1">
      <Badge tone={status === 'Approved' ? 'green' : 'amber'}>{status === 'Approved' ? <Check className="size-3" /> : null}{label(L.status, status)}</Badge>
      {isPaid != null && <Badge tone={isPaid ? 'green' : partial ? 'amber' : 'gray'}>{isPaid ? <><Banknote className="size-3" />{paidText}</> : partial ? partialText : unpaidText}</Badge>}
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
function DetailActions({ type, status, isPaid, isSettled = true, partial, onPay, onEdit, onClose, id }: { type: RecordType; status: string; isPaid?: boolean | null; isSettled?: boolean; partial?: boolean; onPay?: () => void; onEdit: (m: FormMode) => void; onClose: () => void; id: string }) {
  const { isManager } = useAuth()
  const inv = ['worklogs', 'fuel', 'expenses', 'dashboard', 'driver-dashboard', 'reports', 'alerts']
  const approve = useAction((approve: boolean) => api.post('/records/approve', { recordType: type, ids: [id], approve }), { success: 'Güncellendi', invalidate: inv, onSuccess: onClose })
  const del = useAction(() => api.del(`/records/${type}/${id}`), { success: 'Silindi', invalidate: inv, onSuccess: onClose })
  const canDriverEdit = !isManager && status === 'Pending'
  if (isPaid && (isSettled || !isManager)) return <p className="text-[13px] text-stone-500">Ödemesi yapılmış kayıt değiştirilemez.{isManager && ' Düzeltmek için önce Hesap kapatma → Yapılan ödemeler bölümünden ödemeyi geri alın.'}</p>
  return (
    <div className="flex flex-wrap gap-2">
      {onPay && <Button className="w-full" onClick={onPay}><Banknote className="size-4" /> Operatöre öde</Button>}
      {isManager && <Button className="flex-1" variant="secondary" onClick={() => onEdit('correct')}><Pencil className="size-4" /> Düzelt</Button>}
      {isManager && status === 'Pending' && <Button className="flex-1" variant="success" loading={approve.isPending} onClick={() => approve.mutate(true)}><Check className="size-4" /> Onayla</Button>}
      {isManager && status === 'Approved' && !partial && <Button className="flex-1" variant="ghost" loading={approve.isPending} onClick={() => approve.mutate(false)}>Onayı kaldır</Button>}
      {canDriverEdit && <Button className="flex-1" variant="secondary" onClick={() => onEdit('edit')}><Pencil className="size-4" /> Düzenle</Button>}
      {(isManager || canDriverEdit) && !partial && (
        <Button variant="ghost" className="text-red-600" loading={del.isPending} onClick={() => confirmAction('Kayıt silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>
      )}
    </div>
  )
}

/* ====================== PUANTAJ ====================== */
/** Puantaja yapılan ödemelerin listesi. */
function WorkLogPayments({ id }: { id: string }) {
  const { data } = useQuery({ queryKey: ['worklog-payments', id], queryFn: () => api.get<WorkLogPayment[]>(`/worklogs/${id}/payments`) })
  if (!data?.length) return null
  return (
    <div className="mt-4">
      <div className="mb-2 flex items-center gap-1 text-sm font-semibold text-stone-700"><Banknote className="size-4" /> Operatöre yapılan ödemeler</div>
      <div className="rounded-[14px] bg-white px-3 ring-1 ring-stone-200">
        {data.map((p, i) => <DetailRow key={i} label={`${dateTr(p.date)} · ${p.settlementId ? 'Hesap kapatma' : label(L.driverPaymentType, p.type)} · ${label(L.paymentMethod, p.method)}`} value={<b>{tl(p.amount)}</b>} />)}
      </div>
    </div>
  )
}

export function WorkLogsPage({ title = 'Puantaj' }: { title?: string }) {
  const { isManager, user } = useAuth()
  const { f, update, page, setPage } = useFilters()
  const selection = useSelection()
  const [detail, setDetail] = useState<WorkLog | null>(null)
  const [form, setForm] = useState<{ mode: FormMode; record?: WorkLog } | null>(null)
  const [paying, setPaying] = useState<WorkLog | null>(null)
  const showMoney = isManager || user?.showEarningsToDrivers

  const q = useQuery({
    queryKey: ['worklogs', f, page],
    queryFn: () => api.get<PagedWithSummary<WorkLog, WorkLogSummary>>('/worklogs', {
      startDate: f.from, endDate: f.to, driverId: f.driverId, machineId: f.machineId, siteId: f.siteId, status: f.status, paid: f.paid,
      onlyCorrected: f.onlyCorrected, onlyWithOpenAlerts: f.onlyWithOpenAlerts, onlyUnpriced: f.onlyUnpriced, pageNumber: page, pageSize: 50,
    }),
    placeholderData: keepPreviousData,
  })
  const s = q.data?.summary
  const items = q.data?.page.items ?? []

  return (
    <div>
      <PageHeader title={title} subtitle={`${dateTr(f.from)} – ${dateTr(f.to)}`}
        actions={<Button onClick={() => setForm({ mode: 'create' })}><Plus className="size-4" /> Puantaj gir</Button>} />
      <FilterBar f={f} update={update} showUnpriced />
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
          <Stat label="Toplam saat" value={num(s.totalHours)} sub={`${s.dayCount} gün · ${s.count} kayıt`} />
          <Stat label="Fazla mesai" value={num(s.overtimeHours)} />
          <Stat label="Sefer" value={num(s.trips)} sub={[s.volumeM3 ? `${num(s.volumeM3)} m³` : null, s.weightKg ? `${num(s.weightKg)} kg` : null].filter(Boolean).join(' · ') || undefined} />
          {showMoney && <Stat label={isManager ? 'Operatör ücreti' : 'Kazancınız'} value={tl(s.driverCost)} sub={s.unpaidCost ? `${tl(s.unpaidCost)} ödenmedi` : s.driverCost ? 'tamamı ödendi' : undefined} />}
          {isManager && <Stat label="Müşteri tutarı" value={tl(s.billingAmount)} />}
          <Stat label="Onay bekleyen" value={s.pendingCount} tone={s.pendingCount ? 'warn' : 'default'} onClick={s.pendingCount ? () => update({ status: 'Pending' }) : undefined} />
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
                    <div className="tabular text-lg font-bold">{num(workQuantity(w))} <span className="text-sm font-normal text-stone-500">{L.billingShort[w.billingUnit]}</span></div>
                  </div>
                  <div className="truncate text-sm text-stone-600">
                    {[isManager ? w.machineName : null, w.siteName, w.billingUnit !== 'Hour' && w.workedHours ? hours(w.workedHours) : null, w.billingUnit !== 'Trip' && w.tripCount ? `${w.tripCount} sefer` : null, w.startTime ? `${timeShort(w.startTime)}–${timeShort(w.endTime)}` : null].filter(Boolean).join(' · ')}
                  </div>
                  <div className="mt-1 flex flex-wrap items-center justify-between gap-2">
                    <StatusBadges status={w.status} isCorrected={w.isCorrected} alerts={w.openAlertCount} isPaid={w.isPaid} partial={!!w.paidAmount} />
                    {showMoney && w.driverCost != null && <span className="tabular text-sm text-stone-600">{isManager && 'Operatör: '}<b className="text-stone-900">{tl(w.driverCost)}</b><CustomNote normal={w.normalDriverCost} className="text-right" /></span>}
                  </div>
                  {isManager && (
                    <div className="mt-2 flex flex-wrap items-baseline justify-between gap-x-3 rounded-[10px] bg-cream px-2.5 py-1.5 text-[13px]">
                      <span className="min-w-0 truncate text-stone-600">{w.customerName ?? 'Müşteri yok'}</span>
                      <span className="tabular text-right">{w.billingHourlyRate != null || w.normalBillingAmount != null
                        ? <><span className="text-stone-500">{num(workQuantity(w))} {L.billingShort[w.billingUnit]}{w.billingHourlyRate != null && ` × ${unitPrice(w.billingHourlyRate)}`}{w.normalBillingAmount != null ? ' → ' : ' = '}</span><b>{tl(w.billingAmount)}</b><CustomNote normal={w.normalBillingAmount} /></>
                        : <span className="text-amber-700">Müşteri fiyatı girilmemiş</span>}</span>
                    </div>
                  )}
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
          footer={<DetailActions type="WorkLog" id={detail.id} status={detail.status} isPaid={detail.isPaid} isSettled={detail.isSettled} partial={!!detail.paidAmount}
            onPay={isManager && detail.remainingAmount ? () => { setPaying(detail); setDetail(null) } : undefined} onClose={() => setDetail(null)} onEdit={(mode) => { setForm({ mode, record: detail }); setDetail(null) }} />}>
          <StatusBadges status={detail.status} isCorrected={detail.isCorrected} alerts={detail.openAlertCount} isPaid={detail.isPaid} partial={!!detail.paidAmount} />
          <div className="mt-3 rounded-[14px] bg-white px-3 ring-1 ring-stone-200">
            <DetailRow label="Makine" value={detail.machineName ?? '—'} />
            {detail.customerName && <DetailRow label="Müşteri" value={detail.customerName} />}
            <DetailRow label="Şantiye" value={detail.siteName ?? '—'} />
            {detail.startTime && <DetailRow label="Saat aralığı" value={`${timeShort(detail.startTime)} – ${timeShort(detail.endTime)} (mola ${detail.breakMinutes} dk)`} />}
            {(detail.billingUnit === 'Hour' || detail.workedHours > 0) && <DetailRow label="Çalışma" value={hours(detail.workedHours)} />}
            {detail.reportedWorkedHours !== detail.workedHours && <DetailRow label="İlk bildirilen" value={<span className="text-red-600 line-through">{hours(detail.reportedWorkedHours)}</span>} />}
            {detail.overtimeHours > 0 && <DetailRow label="Fazla mesai" value={hours(detail.overtimeHours)} />}
            {(detail.meterStart != null || detail.meterEnd != null) && (
              <DetailRow label="Sayaç" value={`${num(detail.meterStart)} → ${num(detail.meterEnd)} (${num(detail.meterEnd != null && detail.meterStart != null ? detail.meterEnd - detail.meterStart : null)})`} />
            )}
            {detail.tripCount != null && <DetailRow label="Sefer" value={detail.tripCount} />}
            {detail.volumeM3 != null && <DetailRow label="Hacim" value={`${num(detail.volumeM3)} m³`} />}
            {detail.weightKg != null && <DetailRow label="Yük" value={`${num(detail.weightKg)} kg`} />}
            {showMoney && <DetailRow label="Ücret tarifesi" value={detail.payRate != null ? `${tl(detail.payRate)} ${L.payUnit[detail.payType]}` : 'Tanımsız'} />}
            {showMoney && <DetailRow label={isManager ? 'Operatör ücreti' : 'Kazancınız'} value={<><b>{tl(detail.driverCost)}</b><CustomNote normal={detail.normalDriverCost} /></>} />}
            {isManager && !!detail.paidAmount && <DetailRow label="Operatöre ödenen" value={<b>{tl(detail.paidAmount)}</b>} />}
            {isManager && !!detail.remainingAmount && <DetailRow label="Operatöre kalan" value={<b className="text-amber-700">{tl(detail.remainingAmount)}</b>} />}
            {isManager && <DetailRow label="Müşteri tutarı" value={detail.normalBillingAmount != null ? <>{tl(detail.billingAmount)}<CustomNote normal={detail.normalBillingAmount} />{detail.billingHourlyRate != null && <span className="block text-xs font-normal text-stone-500">{num(workQuantity(detail))} {L.billingShort[detail.billingUnit]} × {unitPrice(detail.billingHourlyRate)}</span>}</>
              : detail.billingHourlyRate != null ? `${num(workQuantity(detail))} ${L.billingShort[detail.billingUnit]} × ${unitPrice(detail.billingHourlyRate)} = ${tl(detail.billingAmount)}` : 'Fiyat girilmemiş'} />}
            {isManager && <DetailRow label="O günkü mazot" value={detail.dieselPrice != null ? `${tl(detail.dieselPrice)}/lt` : 'Birazdan otomatik yazılır'} />}
            {detail.notes && <DetailRow label="Not" value={detail.notes} />}
          </div>
          {isManager && !!detail.paidAmount && <WorkLogPayments id={detail.id} />}
          <RevisionHistory type="WorkLog" id={detail.id} />
        </Sheet>
      )}
      {paying && <PaymentForm defaultDriverId={paying.driverId} workLogId={paying.id} onClose={() => setPaying(null)} />}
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
      startDate: f.from, endDate: f.to, driverId: f.driverId, machineId: f.machineId, siteId: f.siteId, status: f.status, paid: f.paid, paymentMethod: f.paymentMethod,
      onlyCorrected: f.onlyCorrected, onlyWithOpenAlerts: f.onlyWithOpenAlerts, pageNumber: page, pageSize: 50,
    }),
    placeholderData: keepPreviousData,
  })
  const s = q.data?.summary
  const items = q.data?.page.items ?? []

  return (
    <div>
      <PageHeader title={title} subtitle={`${dateTr(f.from)} – ${dateTr(f.to)}`} actions={<Button onClick={() => setForm({ mode: 'create' })}><Plus className="size-4" /> Yakıt gir</Button>} />
      <FilterBar f={f} update={update} showMethod />
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
          <Stat label="Toplam litre" value={num(s.totalLiters)} sub={`${s.count} alım`} />
          <Stat label="Toplam tutar" value={tl(s.totalAmount)} />
          <Stat label="Şirket ödedi" value={tl(s.totalAmount - s.paidByDriverAmount)} sub="kart, cari, nakit, havale" />
          <Stat label="Ort. litre fiyatı" value={tl(s.averageUnitPrice)} />
          <Stat label="Operatör cebinden" value={tl(s.paidByDriverAmount)} />
          <Stat label="Onay bekleyen" value={s.pendingCount} tone={s.pendingCount ? 'warn' : 'default'} onClick={s.pendingCount ? () => update({ status: 'Pending' }) : undefined} />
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
                    {[dateTr(x.date), isManager ? x.driverName : null, `${num(x.liters)} lt × ${tl(x.unitPrice)}`].filter(Boolean).join(' · ')}
                  </div>
                  <div className="mt-1 flex flex-wrap gap-1"><Badge tone={x.paymentMethod === 'PaidByDriver' ? 'amber' : 'blue'}>{label(L.paymentMethod, x.paymentMethod)}</Badge><StatusBadges status={x.status} isCorrected={x.isCorrected} alerts={x.openAlertCount} isPaid={x.isPaid} /></div>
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
          <Stat label="Onay bekleyen" value={s.pendingCount} tone={s.pendingCount ? 'warn' : 'default'} onClick={s.pendingCount ? () => update({ status: 'Pending' }) : undefined} />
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

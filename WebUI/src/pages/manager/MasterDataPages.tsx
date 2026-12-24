import { useContext, useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { Plus, Trash2, Wrench, Pencil, UserCheck } from 'lucide-react'
import { api } from '../../lib/api'
import { useAction, useLookups } from '../../lib/hooks'
import { dateTr, L, label, num, numStr, options, parseNum, presetRange, tl, todayIso, unitPrice } from '../../lib/format'
import type { CompanySettings, Customer, DriverDetail, DriverListItem, DriverRate, Machine, MaintenanceRecord, Paged, SettlementDue, Site } from '../../lib/types'
import { Badge, Button, Card, confirmAction, cx, DirtyContext, Empty, ErrorBox, Field, FormSection, Input, NumInput, PageHeader, Pager, Select, Sheet, Spinner, Table, Tabs, Textarea, Toggle } from '../../components/ui'
import { toast } from '../../components/toast'
import { DetailRow } from '../../components/RecordDetail'
import { useOperatorAccount } from '../../components/OperatorAccount'

const MD = ['lookups', 'drivers', 'machines', 'sites', 'customers', 'dashboard']

/* ============================ OPERATÖRLER ============================ */
export function DriversPage() {
  const [search, setSearch] = useState('')
  const [inactive, setInactive] = useState(false)
  const [page, setPage] = useState(1)
  const [openId, setOpenId] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)
  const q = useQuery({
    queryKey: ['drivers', search, inactive, page],
    queryFn: () => api.get<Paged<DriverListItem>>('/drivers', { search, includeInactive: inactive, pageNumber: page, pageSize: 50 }),
    placeholderData: keepPreviousData,
  })
  return (
    <div>
      <PageHeader title="Operatörler" subtitle="Kadrolu ve dışarıdan kiralanan operatör/şoförler"
        actions={<Button onClick={() => setCreating(true)}><Plus className="size-4" /> Operatör ekle</Button>} />
      <div className="mb-4 flex flex-wrap gap-2">
        <Input className="max-w-xs" placeholder="Ara (ad)" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1) }} />
        <Toggle checked={inactive} onChange={(v) => { setInactive(v); setPage(1) }} label="Pasifleri de göster" />
      </div>
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !q.data!.items.length ? <Empty text="Henüz operatör yok." action={<Button onClick={() => setCreating(true)}>İlk operatörü ekle</Button>} /> : (
        <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
          {q.data!.items.map((d) => (
            <Card key={d.id} onClick={() => setOpenId(d.id)} className="p-3">
              <div className="flex items-start justify-between gap-2">
                <div className="min-w-0 truncate font-semibold">{d.fullName}</div>
                <div className="text-right">
                  <div className="tabular font-bold">{d.currentRate != null ? tl(d.currentRate) : <span className="text-red-600">Ücret yok</span>}</div>
                  <div className="text-xs text-stone-500">{d.currentPayType ? L.payType[d.currentPayType] : ''}</div>
                </div>
              </div>
              <div className="mt-2 flex flex-wrap gap-1">
                <Badge tone={d.employmentType === 'Employee' ? 'gray' : 'blue'}>{label(L.employment, d.employmentType)}{d.subcontractorName ? ` · ${d.subcontractorName}` : ''}</Badge>
                {d.hasAccount && <Badge tone="green"><UserCheck className="size-3" />Hesabı var</Badge>}
                {!d.isActive && <Badge tone="red">Pasif</Badge>}
                {d.licenseExpiryDate && d.licenseExpiryDate < todayIso() && <Badge tone="red">Belge süresi doldu</Badge>}
              </div>
            </Card>
          ))}
        </div>
      )}
      {q.data && <Pager page={page} totalPages={q.data.totalPages} total={q.data.totalCount} onChange={setPage} />}
      {creating && <DriverForm onClose={() => setCreating(false)} />}
      {openId && <DriverDetailSheet id={openId} onClose={() => setOpenId(null)} />}
    </div>
  )
}

function DriverForm({ onClose, driver }: { onClose: () => void; driver?: DriverDetail }) {
  const [f, setF] = useState({
    fullName: driver?.fullName ?? '', employmentType: driver?.employmentType ?? 'Employee',
    subcontractorName: driver?.subcontractorName ?? '', licenseInfo: driver?.licenseInfo ?? '', licenseExpiryDate: driver?.licenseExpiryDate ?? '',
    notes: driver?.notes ?? '', isActive: driver?.isActive ?? true,
    createAccount: false,
  })
  const account = useOperatorAccount(f.fullName)
  const [pay, setPay] = useState<PayValue>(() => emptyPay(f.employmentType))
  const set = (k: keyof typeof f) => (v: string | boolean) => setF((s) => ({ ...s, [k]: v }))
  const save = useAction(async () => {
    const base = {
      fullName: f.fullName, employmentType: f.employmentType, subcontractorName: f.subcontractorName || null,
      licenseInfo: f.licenseInfo || null, licenseExpiryDate: f.licenseExpiryDate || null, notes: f.notes || null,
    }
    if (driver) return api.put(`/drivers/${driver.id}`, { ...base, isActive: f.isActive })
    return api.post('/drivers', {
      ...base,
      initialRate: parseNum(pay.amount) ? { effectiveFrom: todayIso(), ...payBody(pay) } : null,
      account: f.createAccount ? account.body() : null,
    })
  }, { success: driver ? 'Operatör güncellendi' : 'Operatör eklendi', invalidate: [...MD, 'driver', 'users'], onSuccess: onClose })

  const submit = () => {
    if (!f.fullName.trim()) return toast.error('Ad soyad girin')
    const problem = !driver && f.createAccount ? account.problem() : null
    if (problem) return toast.error(problem)
    save.mutate(undefined)
  }
  return (
    <Sheet open onClose={onClose} title={driver ? 'Operatörü düzenle' : 'Operatör ekle'} description="Operatöre hesap açarsanız telefonundan kendi puantaj ve yakıt kayıtlarını girebilir."
      footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>}>
      <div className="space-y-3">
        <Field label="Ad soyad *"><Input value={f.fullName} onChange={(e) => set('fullName')(e.target.value)} /></Field>
        <div className="grid grid-cols-2 gap-3">
          <Field label="Çalışma şekli"><Select value={f.employmentType} onChange={(e) => { set('employmentType')(e.target.value); if (!driver) setPay(emptyPay(e.target.value)) }} options={options(L.employment)} /></Field>
          {f.employmentType === 'Subcontractor' && <Field label="Bağlı olduğu firma"><Input value={f.subcontractorName} onChange={(e) => set('subcontractorName')(e.target.value)} /></Field>}
          <Field label="Ehliyet / operatör belgesi"><Input value={f.licenseInfo} onChange={(e) => set('licenseInfo')(e.target.value)} placeholder="G sınıfı, SRC..." /></Field>
          <Field label="Belge geçerlilik"><Input type="date" value={f.licenseExpiryDate} onChange={(e) => set('licenseExpiryDate')(e.target.value)} /></Field>
        </div>
        {!driver && (
          <>
            <FormSection title="Ücret" hint="Boş bırakırsanız sonra operatör kartından belirleyebilirsiniz.">
              <PayFields value={pay} onChange={setPay} />
            </FormSection>
            <div className="space-y-3 rounded-[14px] bg-white p-3 ring-1 ring-stone-200">
              <Toggle checked={f.createAccount} onChange={set('createAccount')} label="Giriş hesabı aç" hint="Operatör kendi telefonundan puantaj ve yakıt girebilsin" />
              {f.createAccount && account.fields}
            </div>
          </>
        )}
        <Field label="Not"><Textarea value={f.notes} onChange={(e) => set('notes')(e.target.value)} /></Field>
        {driver && <Toggle checked={f.isActive} onChange={set('isActive')} label="Aktif" hint="Pasif operatör listelerde görünmez, giriş yapamaz" />}
      </div>
    </Sheet>
  )
}

function DriverDetailSheet({ id, onClose }: { id: string; onClose: () => void }) {
  const q = useQuery({ queryKey: ['driver', id], queryFn: () => api.get<DriverDetail>(`/drivers/${id}`) })
  const [editing, setEditing] = useState(false)
  const [rateOpen, setRateOpen] = useState(false)
  const [accountOpen, setAccountOpen] = useState(false)
  const del = useAction(() => api.del(`/drivers/${id}`), { success: 'Operatör silindi', invalidate: MD, onSuccess: onClose })
  const removeRate = useAction((rateId: string) => api.del(`/drivers/${id}/rates/${rateId}`), { success: 'Ücret değişikliği geri alındı', invalidate: ['driver', 'drivers'] })
  const d = q.data
  return (
    <>
      <Sheet open={!editing && !rateOpen && !accountOpen} onClose={onClose} title={d?.fullName ?? 'Operatör'} wide noCancel
        footer={d && (
          <div className="flex gap-2">
            <Button variant="secondary" className="flex-1" onClick={() => setEditing(true)}><Pencil className="size-4" /> Düzenle</Button>
            <Button variant="ghost" className="text-red-600" loading={del.isPending} onClick={() => confirmAction('Operatör silinsin mi? Geçmiş kayıtları korunur, giriş hesabının şirketinizle bağı kesilir.') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>
          </div>
        )}>
        {q.isLoading || !d ? <Spinner /> : (
          <div className="space-y-4">
            <div className="rounded-[14px] bg-white px-3 ring-1 ring-stone-200">
              <DetailRow label="Çalışma şekli" value={`${label(L.employment, d.employmentType)}${d.subcontractorName ? ` (${d.subcontractorName})` : ''}`} />
              <DetailRow label="Kullanıcı adı" value={d.hasAccount ? d.username ?? '—' : <Button size="sm" variant="secondary" onClick={() => setAccountOpen(true)}><UserCheck className="size-4" /> Giriş hesabı aç</Button>} />
              {d.email && <DetailRow label="E-posta" value={d.email} />}
              {d.licenseInfo && <DetailRow label="Belge" value={`${d.licenseInfo}${d.licenseExpiryDate ? ` · ${dateTr(d.licenseExpiryDate)}` : ''}`} />}
              {d.notes && <DetailRow label="Not" value={d.notes} />}
            </div>
            <DriverDueCard driverId={d.id} />
            <CurrentRateCard rates={d.rates} onChange={() => setRateOpen(true)} onUndo={(r) => confirmAction('Son ücret değişikliği geri alınsın mı? Bir önceki ücret yeniden güncel olur. Girilmiş kayıtların ücreti değişmez.') && removeRate.mutate(r.id)} />
            <div className="flex flex-wrap gap-2 text-sm">
              <Link className="rounded-full bg-white px-4 py-2 text-sm font-semibold ring-1 ring-stone-300" to={`/worklogs?driverId=${d.id}`}>Puantajları</Link>
              <Link className="rounded-full bg-white px-4 py-2 text-sm font-semibold ring-1 ring-stone-300" to={`/fuel?driverId=${d.id}`}>Yakıtları</Link>
              <Link className="rounded-full bg-white px-4 py-2 text-sm font-semibold ring-1 ring-stone-300" to={`/payments?driverId=${d.id}`}>Ödemeleri</Link>
            </div>
          </div>
        )}
      </Sheet>
      {editing && d && <DriverForm driver={d} onClose={() => setEditing(false)} />}
      {rateOpen && d && <RateForm driver={d} onClose={() => setRateOpen(false)} />}
      {accountOpen && d && <DriverAccountForm driver={d} onClose={() => setAccountOpen(false)} />}
    </>
  )
}

function DriverAccountForm({ driver, onClose }: { driver: DriverDetail; onClose: () => void }) {
  const account = useOperatorAccount(driver.fullName)
  const save = useAction(() => api.post('/users', { ...account.body(), role: 'Driver', driverId: driver.id }),
    { success: 'Giriş hesabı bağlandı', invalidate: ['driver', 'drivers', 'users'], onSuccess: onClose })
  const submit = () => { const p = account.problem(); if (p) toast.error(p); else save.mutate(undefined) }
  return (
    <Sheet open onClose={onClose} title={`Giriş hesabı · ${driver.fullName}`} description="Operatör kullanıcı adı ve şifresiyle girip kendi kayıtlarını ekler."
      footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>}>
      {account.fields}
    </Sheet>
  )
}

/* ---------- Ücret (tek tarife + fazla mesai) ---------- */
type PayValue = { payType: string; amount: string; overtimeEnabled: boolean; standardDailyHours: string; overtime: string }
const emptyPay = (employment: string): PayValue => ({ payType: employment === 'Subcontractor' ? 'Hourly' : 'Daily', amount: '', overtimeEnabled: employment !== 'Subcontractor', standardDailyHours: '', overtime: '' })
const payBody = (p: PayValue) => ({
  payType: p.payType, amount: parseNum(p.amount), overtimeEnabled: p.overtimeEnabled,
  standardDailyHours: p.overtimeEnabled ? parseNum(p.standardDailyHours) : null, overtimeHourlyRate: p.overtimeEnabled ? parseNum(p.overtime) : null,
})
const payUnit: Record<string, string> = { Hourly: 'saat başı', Daily: 'gün başı (yevmiye)', Monthly: 'aylık maaş' }

function useCompanySettings() {
  return useQuery({ queryKey: ['settings'], queryFn: () => api.get<CompanySettings>('/company/settings'), staleTime: 300_000 })
}

/** Örnek bir gün için hesap: kullanıcı kuralı rakamla görsün. */
function payExample(p: PayValue, companyHours: number, multiplier: number) {
  const amount = parseNum(p.amount)
  if (!amount) return null
  const std = p.overtimeEnabled ? parseNum(p.standardDailyHours) ?? companyHours : 24
  const worked = p.overtimeEnabled ? std + 2 : 10
  const ot = Math.max(0, worked - std), reg = worked - ot
  const otRate = parseNum(p.overtime) ?? (p.payType === 'Hourly' ? amount : p.payType === 'Daily' ? amount / std : amount / 225) * multiplier
  if (p.payType === 'Hourly') {
    const total = reg * amount + ot * otRate
    return ot > 0 ? `${num(worked)} saat çalışırsa: ${num(reg)} sa × ${tl(amount)} + ${num(ot)} sa fazla mesai × ${tl(otRate)} = ${tl(total)}` : `${num(worked)} saat çalışırsa: ${num(worked)} × ${tl(amount)} = ${tl(total)} (fazla mesai yok)`
  }
  if (p.payType === 'Daily') {
    const total = amount + ot * otRate
    return ot > 0 ? `${num(worked)} saat çalışırsa: yevmiye ${tl(amount)} + ${num(ot)} sa fazla mesai × ${tl(otRate)} = ${tl(total)}` : `Kaç saat çalışırsa çalışsın günlük ${tl(amount)} (fazla mesai yok)`
  }
  return ot > 0 ? `Maaş ${tl(amount)}/ay. ${num(worked)} saat çalıştığı gün için ayrıca ${num(ot)} sa × ${tl(otRate)} = ${tl(ot * otRate)} fazla mesai` : `Maaş ${tl(amount)}/ay, fazla mesai ödenmez`
}

function PayFields({ value: p, onChange }: { value: PayValue; onChange: (v: PayValue) => void }) {
  const s = useCompanySettings().data
  const companyHours = s?.standardDailyHours ?? 9, mult = s?.overtimeMultiplier ?? 1.5
  const set = (patch: Partial<PayValue>) => onChange({ ...p, ...patch })
  const amount = parseNum(p.amount)
  const std = parseNum(p.standardDailyHours) ?? companyHours
  const autoOt = amount ? (p.payType === 'Hourly' ? amount : p.payType === 'Daily' ? amount / std : amount / 225) * mult : null
  const example = payExample(p, companyHours, mult)
  const markDirty = useContext(DirtyContext)
  return (
    <div className="space-y-3">
      <div className="flex rounded-full bg-cream-deep p-1 text-sm">
        {(['Hourly', 'Daily', 'Monthly'] as const).map((t) => (
          <button key={t} type="button" onClick={() => { markDirty?.(); set({ payType: t }) }}
            className={cx('h-9 flex-1 rounded-full transition', p.payType === t ? 'bg-olive-800 font-semibold text-cream' : 'text-stone-600')}>
            {{ Hourly: 'Saatlik', Daily: 'Günlük', Monthly: 'Aylık' }[t]}
          </button>
        ))}
      </div>
      <Field label={`Ücret (TL, ${payUnit[p.payType]})`}><NumInput value={p.amount} onChange={(e) => set({ amount: e.target.value })} className="text-lg" placeholder="0" /></Field>
      <div className="rounded-[10px] border border-stone-200 p-3">
        <Toggle checked={p.overtimeEnabled} onChange={(v) => set({ overtimeEnabled: v })} label="Fazla mesai ödenir"
          hint={p.overtimeEnabled ? 'Günlük normal süreyi aşan saatler fazla mesai ücretiyle ödenir.' : 'Her çalışılan saat aynı ücretle hesaplanır (dışarıdan saatlik çalışanlarda genelde böyledir).'} />
        {p.overtimeEnabled && (
          <div className="mt-3 grid grid-cols-2 gap-3">
            <Field label="Günlük normal süre (saat)" hint={`Boşsa şirket ayarı: ${num(companyHours)} saat`}>
              <NumInput value={p.standardDailyHours} onChange={(e) => set({ standardDailyHours: e.target.value })} placeholder={num(companyHours)} />
            </Field>
            <Field label="Fazla mesai saat ücreti (TL)" hint={autoOt ? `Boşsa: ${tl(autoOt)} (×${num(mult)})` : `Boşsa saat ücreti ×${num(mult)}`}>
              <NumInput value={p.overtime} onChange={(e) => set({ overtime: e.target.value })} placeholder={autoOt ? num(Math.round(autoOt * 100) / 100) : 'Otomatik'} />
            </Field>
          </div>
        )}
      </div>
      {example && <div className="rounded-[10px] bg-cream px-3 py-2.5 text-[13px] text-stone-700"><span className="font-semibold">Örnek: </span>{example}</div>}
    </div>
  )
}

function rateSummary(r: DriverRate, companyHours: number) {
  const ot = !r.overtimeEnabled ? 'Fazla mesai yok' : `${num(r.standardDailyHours ?? companyHours)} saatten sonrası fazla mesai${r.overtimeHourlyRate ? ` (${tl(r.overtimeHourlyRate)}/sa)` : ''}`
  return `${L.payType[r.payType]} · ${ot}`
}

/** Bu ay sonu itibarıyla operatöre verilecek tutar. */
function DriverDueCard({ driverId }: { driverId: string }) {
  const r = presetRange('month')
  const { data: d } = useQuery({ queryKey: ['settlements', 'due', r, driverId, 'all'], staleTime: 0, queryFn: () => api.get<SettlementDue>(`/settlements/due/${driverId}`, { from: r.from, to: r.to, includePrevious: true }) })
  if (!d) return null
  return (
    <FormSection title="Verilecek" hint="Bu ay ve öncesinden ödenmemiş her şey, avanslar düşülmüş.">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div className={cx('tabular font-display text-2xl font-extrabold', d.netAmount < 0 && 'text-red-600')}>{tl(d.netAmount)}</div>
          <div className="text-xs text-stone-500">{d.netAmount < 0 ? 'Fazla avans verilmiş' : d.hasOpenItems ? `${d.workLogCount} ödenmemiş puantaj` : 'Ödenmemiş kayıt yok'}</div>
        </div>
        <Link className="rounded-full bg-white px-4 py-2 text-sm font-semibold ring-1 ring-stone-300" to={`/settlements?driverId=${driverId}`}>Hesabı kapat</Link>
      </div>
    </FormSection>
  )
}

function CurrentRateCard({ rates, onChange, onUndo }: { rates: DriverRate[]; onChange: () => void; onUndo: (r: DriverRate) => void }) {
  const [showHistory, setShowHistory] = useState(false)
  const companyHours = useCompanySettings().data?.standardDailyHours ?? 9
  const today = todayIso()
  const current = rates.find((r) => r.effectiveFrom <= today) ?? null
  const upcoming = rates.filter((r) => r.effectiveFrom > today)
  const latest = rates[0]
  const past = rates.filter((r) => r !== current && !upcoming.includes(r))
  return (
    <FormSection title="Ücret" hint="Her puantaj girildiği gündeki ücreti saklar; ücreti değiştirmek eski kayıtları değiştirmez.">
      {current ? (
        <div className="flex flex-wrap items-end justify-between gap-3">
          <div>
            <div className="tabular font-display text-2xl font-extrabold">{tl(current.amount)} <span className="text-sm font-semibold text-stone-500">/ {payUnit[current.payType]}</span></div>
            <div className="text-[13px] text-stone-600">{rateSummary(current, companyHours)}</div>
            <div className="text-xs text-stone-500">{dateTr(current.effectiveFrom)} tarihinden beri</div>
          </div>
          <Button size="sm" onClick={onChange}><Pencil className="size-4" /> Ücreti değiştir</Button>
        </div>
      ) : (
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="text-sm text-red-600">Ücret belirlenmemiş — puantajlarda ücret hesaplanmaz.</div>
          <Button size="sm" onClick={onChange}><Plus className="size-4" /> Ücret belirle</Button>
        </div>
      )}
      {upcoming.map((r) => (
        <div key={r.id} className="mt-3 rounded-[10px] bg-brand-50 px-3 py-2 text-[13px] text-brand-700">
          <b>{dateTr(r.effectiveFrom)}</b> itibarıyla yeni ücret: <b>{tl(r.amount)}</b> / {payUnit[r.payType]}
        </div>
      ))}
      {(past.length > 0 || latest) && (
        <div className="mt-3 border-t border-stone-200 pt-2">
          <button type="button" className="text-[13px] font-semibold text-brand-600" onClick={() => setShowHistory(!showHistory)}>
            {showHistory ? 'Ücret geçmişini gizle' : `Ücret geçmişi (${rates.length})`}
          </button>
          {showHistory && (
            <ul className="mt-2 divide-y divide-stone-100 text-[13px]">
              {rates.map((r) => (
                <li key={r.id} className="flex items-center gap-2 py-2">
                  <div className="min-w-0 flex-1">
                    <div className="tabular font-semibold">{tl(r.amount)} / {payUnit[r.payType]}</div>
                    <div className="text-xs text-stone-500">{dateTr(r.effectiveFrom)} – {r.validUntil ? dateTr(r.validUntil) : 'bugün'} · {rateSummary(r, companyHours)}</div>
                  </div>
                  {r === latest && rates.length > 0 && (
                    <button type="button" className="rounded-full px-2 py-1 text-xs font-semibold text-red-600 hover:bg-red-50" onClick={() => onUndo(r)}>Geri al</button>
                  )}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </FormSection>
  )
}

function RateForm({ driver, onClose }: { driver: DriverDetail; onClose: () => void }) {
  const latest = driver.rates[0]
  const [pay, setPay] = useState<PayValue>(() => latest
    ? { payType: latest.payType, amount: '', overtimeEnabled: latest.overtimeEnabled, standardDailyHours: numStr(latest.standardDailyHours), overtime: '' }
    : emptyPay(driver.employmentType))
  const [effectiveFrom, setEffectiveFrom] = useState(() => (latest && latest.effectiveFrom > todayIso() ? latest.effectiveFrom : todayIso()))
  const [note, setNote] = useState('')
  const [apply, setApply] = useState(false)
  const replacing = latest?.effectiveFrom === effectiveFrom
  const save = useAction(() => api.post<number>(`/drivers/${driver.id}/rates`, {
    effectiveFrom, ...payBody(pay), note: note || null, applyToExistingRecords: apply,
  }), {
    invalidate: ['driver', 'drivers', 'worklogs', 'reports'],
    onSuccess: (n) => { toast.success(apply && n ? `Ücret kaydedildi, ${n} puantaj yeniden hesaplandı` : 'Ücret kaydedildi'); onClose() },
  })
  return (
    <Sheet open onClose={onClose} title={latest ? 'Ücreti değiştir' : 'Ücret belirle'}
      description={latest ? `Güncel ücret: ${tl(latest.amount)} / ${payUnit[latest.payType]}. Yeni ücret seçtiğiniz günden itibaren geçerli olur.` : 'Bu operatörün puantajları bu ücretle hesaplanır.'}
      footer={<Button className="w-full" size="lg" loading={save.isPending} disabled={!parseNum(pay.amount)} onClick={() => save.mutate(undefined)}>Kaydet</Button>}>
      <div className="space-y-4">
        <FormSection title="Yeni ücret"><PayFields value={pay} onChange={setPay} /></FormSection>
        <FormSection title="Ne zamandan itibaren?">
          <div className="space-y-3">
            <Field label="Geçerlilik başlangıcı" hint={replacing ? 'Güncel ücretle aynı gün: güncel ücret bununla düzeltilir.' : latest ? `Bu güne kadar ${tl(latest.amount)} geçerli kalır.` : undefined}>
              <Input type="date" min={latest?.effectiveFrom} value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} />
            </Field>
            <Field label="Not"><Input value={note} onChange={(e) => setNote(e.target.value)} placeholder="Örn: Ocak zammı" /></Field>
          </div>
        </FormSection>
        <div className={cx('rounded-[14px] border p-4', apply ? 'border-amber-300 bg-amber-50' : 'border-stone-200 bg-white')}>
          <Toggle checked={apply} onChange={setApply} label="Geriye dönük uygula (normalde kapalı)"
            hint={`Sadece ücreti geç girdiyseniz açın. Örn: zam ${dateTr(effectiveFrom)} itibarıyla anlaşıldı ama bugün giriliyor. Açıkken o tarihten sonra girilmiş puantajların ücreti yeni ücretle yeniden hesaplanır ve kayıt geçmişine yazılır. Elle ücreti değiştirilmiş kayıtlara dokunulmaz.`} />
        </div>
      </div>
    </Sheet>
  )
}

/* ============================ MAKİNELER ============================ */
export function MachinesPage() {
  const [tab, setTab] = useState<'list' | 'maintenance'>('list')
  return (
    <div>
      <PageHeader title="Makineler" subtitle="Ekskavatör, kamyon ve diğer iş makineleri" />
      <Tabs value={tab} onChange={setTab} items={[{ value: 'list', label: 'Makine listesi' }, { value: 'maintenance', label: 'Bakım kayıtları' }]} />
      {tab === 'list' ? <MachineList /> : <MaintenanceList />}
    </div>
  )
}

function MachineList() {
  const [search, setSearch] = useState('')
  const [form, setForm] = useState<{ machine?: Machine } | null>(null)
  const [maint, setMaint] = useState<Machine | null>(null)
  const q = useQuery({ queryKey: ['machines', search], queryFn: () => api.get<Paged<Machine>>('/machines', { search, pageSize: 100 }) })
  return (
    <>
      <div className="mb-4 flex flex-wrap gap-2">
        <Input className="max-w-xs" placeholder="Ara (ad, plaka)" value={search} onChange={(e) => setSearch(e.target.value)} />
        <Button onClick={() => setForm({})}><Plus className="size-4" /> Makine ekle</Button>
      </div>
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !q.data!.items.length ? <Empty text="Henüz makine yok." /> : (
        <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
          {q.data!.items.map((m) => {
            const due = m.remainingToService != null && m.remainingToService <= 25
            return (
              <Card key={m.id} className="p-3">
                <div className="flex items-start justify-between gap-2">
                  <div className="min-w-0">
                    <div className="truncate font-semibold">{m.name}</div>
                    <div className="text-sm text-stone-500">{label(L.machineType, m.type)}{m.plateNumber ? ` · ${m.plateNumber}` : ''}</div>
                  </div>
                  <Badge tone={m.ownership === 'Owned' ? 'gray' : 'blue'}>{label(L.ownership, m.ownership)}</Badge>
                </div>
                <div className="mt-2 grid grid-cols-2 gap-1 text-sm">
                  <span className="text-stone-500">Sayaç</span><span className="tabular text-right">{num(m.currentMeterReading)} {L.meterUnit[m.meterType]}</span>
                  {m.nextServiceAt != null && <><span className="text-stone-500">Sonraki bakım</span><span className={`tabular text-right ${due ? 'font-semibold text-red-600' : ''}`}>{num(m.nextServiceAt)} ({num(m.remainingToService)} kaldı)</span></>}
                  {m.defaultHourlyBillingRate != null && <><span className="text-stone-500">Müşteri fiyatı</span><span className="tabular text-right">{unitPrice(m.defaultHourlyBillingRate)}/{L.billingShort[m.billingUnit]}</span></>}
                  {m.type === 'DumpTruck' && m.billingUnit === 'Hour' && <span className="col-span-2 mt-1 rounded-[8px] bg-amber-50 px-2 py-1 text-xs text-amber-700">Hesaplama birimi seçilmemiş. Düzenle'ye basıp sefer, m³ veya kg seçin.</span>}
                  {m.inspectionExpiryDate && <><span className="text-stone-500">Muayene</span><span className={`text-right ${m.inspectionExpiryDate < todayIso() ? 'text-red-600' : ''}`}>{dateTr(m.inspectionExpiryDate)}</span></>}
                  {m.insuranceExpiryDate && <><span className="text-stone-500">Sigorta</span><span className={`text-right ${m.insuranceExpiryDate < todayIso() ? 'text-red-600' : ''}`}>{dateTr(m.insuranceExpiryDate)}</span></>}
                </div>
                <div className="mt-3 flex gap-2">
                  <Button size="sm" variant="secondary" className="flex-1" onClick={() => setForm({ machine: m })}><Pencil className="size-4" /> Düzenle</Button>
                  <Button size="sm" variant="secondary" className="flex-1" onClick={() => setMaint(m)}><Wrench className="size-4" /> Bakım gir</Button>
                </div>
              </Card>
            )
          })}
        </div>
      )}
      {form && <MachineForm machine={form.machine} onClose={() => setForm(null)} />}
      {maint && <MaintenanceForm machine={maint} onClose={() => setMaint(null)} />}
    </>
  )
}

function MachineForm({ machine, onClose }: { machine?: Machine; onClose: () => void }) {
  const [f, setF] = useState({
    name: machine?.name ?? '', type: machine?.type ?? 'Excavator', plateNumber: machine?.plateNumber ?? '', brand: machine?.brand ?? '',
    model: machine?.model ?? '', year: machine?.year?.toString() ?? '', serialNumber: machine?.serialNumber ?? '',
    billingUnit: machine?.billingUnit as string ?? 'Hour', ownership: machine?.ownership ?? 'Owned', rentalSupplier: machine?.rentalSupplier ?? '', rentalCostPerHour: numStr(machine?.rentalCostPerHour),
    defaultHourlyBillingRate: numStr(machine?.defaultHourlyBillingRate), meterType: machine?.meterType ?? 'HourMeter',
    currentMeterReading: numStr(machine?.currentMeterReading ?? 0), serviceInterval: numStr(machine?.serviceInterval ?? 250),
    lastServiceMeterReading: numStr(machine?.lastServiceMeterReading), inspectionExpiryDate: machine?.inspectionExpiryDate ?? '',
    insuranceExpiryDate: machine?.insuranceExpiryDate ?? '', notes: machine?.notes ?? '',
  })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const isTruck = f.type === 'DumpTruck'
  const unitMissing = isTruck && f.billingUnit === 'Hour' // kamyon saatle hesaplanmaz; seçim bekleniyor
  /** Birim değişince eski birimin fiyatı geçersizdir, yeniden girilir. */
  const setUnit = (unit: string) => setF((s) => (s.billingUnit === unit ? s : { ...s, billingUnit: unit, defaultHourlyBillingRate: '' }))
  const setType = (type: string) => {
    const truck = type === 'DumpTruck'
    if (truck !== isTruck) setF((s) => ({ ...s, type, billingUnit: truck ? 'Trip' : 'Hour', defaultHourlyBillingRate: '', meterType: truck ? 'Odometer' : 'HourMeter', serviceInterval: truck ? '' : '250' }))
    else setF((s) => ({ ...s, type }))
  }
  const save = useAction(async () => {
    const body = {
      ...f, year: parseNum(f.year), rentalCostPerHour: parseNum(f.rentalCostPerHour), defaultHourlyBillingRate: parseNum(f.defaultHourlyBillingRate),
      currentMeterReading: parseNum(f.currentMeterReading) ?? 0, serviceInterval: parseNum(f.serviceInterval), lastServiceMeterReading: parseNum(f.lastServiceMeterReading),
      plateNumber: f.plateNumber || null, brand: f.brand || null, model: f.model || null, serialNumber: f.serialNumber || null,
      rentalSupplier: f.rentalSupplier || null, inspectionExpiryDate: f.inspectionExpiryDate || null, insuranceExpiryDate: f.insuranceExpiryDate || null, notes: f.notes || null,
    }
    return machine ? api.put(`/machines/${machine.id}`, body) : api.post('/machines', body)
  }, { success: 'Makine kaydedildi', invalidate: MD, onSuccess: onClose })
  const del = useAction(() => api.del(`/machines/${machine!.id}`), { success: 'Makine silindi', invalidate: MD, onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={machine ? 'Makineyi düzenle' : 'Makine ekle'} description="Fatura fiyatı, bakım aralığı ve belge tarihleri raporlarda ve uyarılarda kullanılır." wide
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" loading={save.isPending} onClick={() => (!f.name.trim() ? toast.error('Makinenin adını yazın') : unitMissing ? toast.error('Kamyon için sefer, metreküp veya kilogram seçin') : save.mutate(undefined))}>Kaydet</Button>
        {machine && <Button variant="ghost" className="text-red-600" onClick={() => confirmAction('Makine silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
        <Field label="Ad *" className="col-span-2 sm:col-span-1"><Input value={f.name} onChange={set('name')} placeholder="CAT 320 / 34 ABC 12" /></Field>
        <Field label="Tür"><Select value={f.type} onChange={(e) => setType(e.target.value)} options={options(L.machineType)} /></Field>
        <Field label="Plaka"><Input value={f.plateNumber} onChange={set('plateNumber')} /></Field>
        <Field label="Marka"><Input value={f.brand} onChange={set('brand')} /></Field>
        <Field label="Model"><Input value={f.model} onChange={set('model')} /></Field>
        <Field label="Yıl"><NumInput inputMode="numeric" value={f.year} onChange={set('year')} /></Field>
        <Field label="Şase / seri no"><Input value={f.serialNumber} onChange={set('serialNumber')} /></Field>
        <Field label="Mülkiyet"><Select value={f.ownership} onChange={set('ownership')} options={options(L.ownership)} /></Field>
        {f.ownership === 'Rented' && <>
          <Field label="Kiralanan firma"><Input value={f.rentalSupplier} onChange={set('rentalSupplier')} /></Field>
          <Field label="Kira saat ücreti (TL)"><NumInput value={f.rentalCostPerHour} onChange={set('rentalCostPerHour')} /></Field>
        </>}
        <div className="col-span-2 grid gap-3 rounded-[14px] border border-stone-200 bg-white p-4 sm:col-span-3 sm:grid-cols-2">
          {isTruck ? (
            <div>
              <div className="mb-1.5 text-[13px] font-semibold text-stone-800">Neye göre hesaplanır? <span className="text-red-500">*</span></div>
              <UnitPicker value={f.billingUnit} onChange={setUnit} />
              <p className="mt-1.5 text-xs text-stone-500">Puantaj girilirken operatörden ve sizden bu miktar istenir.</p>
            </div>
          ) : <Field label="Sayaç türü"><Select value={f.meterType} onChange={set('meterType')} options={options(L.meterType)} /></Field>}
          {!unitMissing && (
            <Field label={isTruck ? `Müşteriye ${L.billingShort[f.billingUnit]} fiyatı (TL)` : 'Müşteriye saat fiyatı (TL)'}
              hint={f.billingUnit === 'Kilogram' && parseNum(f.defaultHourlyBillingRate) ? `Tonu ${tl(parseNum(f.defaultHourlyBillingRate)! * 1000)}` : f.billingUnit === 'Trip' ? 'Şantiyede ayrı sefer fiyatı varsa o geçerli olur' : 'Yeni puantajlara otomatik işlenir'}>
              <NumInput value={f.defaultHourlyBillingRate} onChange={set('defaultHourlyBillingRate')} placeholder={f.billingUnit === 'Kilogram' ? 'Örn: 0,125' : undefined} />
            </Field>
          )}
        </div>
        <Field label={isTruck ? 'Güncel kilometre' : 'Güncel sayaç'} hint={isTruck ? 'Sadece bakım takibi için' : undefined}><NumInput value={f.currentMeterReading} onChange={set('currentMeterReading')} /></Field>
        <Field label="Bakım aralığı" hint={isTruck ? 'Örn: her 15000 km' : 'Örn: her 250 saatte'}><NumInput value={f.serviceInterval} onChange={set('serviceInterval')} /></Field>
        <Field label="Son bakım sayacı"><NumInput value={f.lastServiceMeterReading} onChange={set('lastServiceMeterReading')} /></Field>
        <Field label="Muayene bitiş"><Input type="date" value={f.inspectionExpiryDate} onChange={set('inspectionExpiryDate')} /></Field>
        <Field label="Sigorta bitiş"><Input type="date" value={f.insuranceExpiryDate} onChange={set('insuranceExpiryDate')} /></Field>
        <Field label="Not" className="col-span-2 sm:col-span-3"><Textarea value={f.notes} onChange={set('notes')} /></Field>
      </div>
    </Sheet>
  )
}

function UnitPicker({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const markDirty = useContext(DirtyContext)
  return (
    <div className="flex rounded-full bg-cream-deep p-1 text-sm">
      {(['Trip', 'CubicMeter', 'Kilogram'] as const).map((u) => (
        <button key={u} type="button" onClick={() => { markDirty?.(); onChange(u) }}
          className={cx('h-9 flex-1 rounded-full transition', value === u ? 'bg-olive-800 font-semibold text-cream' : 'text-stone-600')}>{{ Trip: 'Sefer', CubicMeter: 'Metreküp', Kilogram: 'Kilogram' }[u]}</button>
      ))}
    </div>
  )
}

function MaintenanceForm({ machine, onClose }: { machine: Machine; onClose: () => void }) {
  const [f, setF] = useState({ date: todayIso(), type: 'PeriodicService', meterReading: numStr(machine.currentMeterReading), cost: '', performedBy: '', description: '', reset: true })
  const save = useAction(() => api.post('/machines/maintenance', {
    machineId: machine.id, date: f.date, type: f.type, meterReading: parseNum(f.meterReading), cost: parseNum(f.cost) ?? 0,
    performedBy: f.performedBy || null, description: f.description || null, resetsServiceCounter: f.reset,
  }), { success: 'Bakım kaydedildi', invalidate: [...MD, 'maintenance', 'reports'], onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={`Bakım · ${machine.name}`} description="Bakım kaydı bir sonraki bakımın ne zaman geleceğini hesaplar." footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={() => save.mutate(undefined)}>Kaydet</Button>}>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Tarih"><Input type="date" value={f.date} onChange={(e) => setF({ ...f, date: e.target.value })} /></Field>
        <Field label="Tür"><Select value={f.type} onChange={(e) => setF({ ...f, type: e.target.value })} options={options(L.maintenanceType)} /></Field>
        <Field label="Sayaç"><NumInput value={f.meterReading} onChange={(e) => setF({ ...f, meterReading: e.target.value })} /></Field>
        <Field label="Maliyet (TL)"><NumInput value={f.cost} onChange={(e) => setF({ ...f, cost: e.target.value })} /></Field>
        <Field label="Yapan (servis/usta)" className="col-span-2"><Input value={f.performedBy} onChange={(e) => setF({ ...f, performedBy: e.target.value })} /></Field>
        <Field label="Açıklama" className="col-span-2"><Textarea value={f.description} onChange={(e) => setF({ ...f, description: e.target.value })} placeholder="Değişen parçalar, yağ türü..." /></Field>
        <div className="col-span-2"><Toggle checked={f.reset} onChange={(v) => setF({ ...f, reset: v })} label="Bakım sayacını sıfırla" hint="Sonraki bakım bu sayaçtan itibaren hesaplanır" /></div>
      </div>
    </Sheet>
  )
}

function MaintenanceList() {
  const { data: lk } = useLookups()
  const [machineId, setMachineId] = useState('')
  const q = useQuery({ queryKey: ['maintenance', machineId], queryFn: () => api.get<Paged<MaintenanceRecord>>('/machines/maintenance', { machineId, pageSize: 100 }) })
  const del = useAction((id: string) => api.del(`/machines/maintenance/${id}`), { success: 'Silindi', invalidate: ['maintenance', 'machines'] })
  return (
    <>
      <Select size="sm" className="mb-4 max-w-xs" value={machineId} onChange={(e) => setMachineId(e.target.value)} placeholder="Tüm makineler" options={(lk?.machines ?? []).map((m) => ({ value: m.id, label: m.name }))} />
      {q.isLoading ? <Spinner /> : !q.data?.items.length ? <Empty text="Bakım kaydı yok." /> : (
        <Table head={['Tarih', 'Makine', 'Tür', 'Sayaç', 'Maliyet', 'Yapan', 'Açıklama', '']}>
          {q.data.items.map((m) => (
            <tr key={m.id}>
              <td>{dateTr(m.date)}</td><td>{m.machineName}</td><td>{label(L.maintenanceType, m.type)}</td><td className="tabular">{num(m.meterReading)}</td>
              <td className="tabular">{tl(m.cost)}</td><td>{m.performedBy}</td><td className="max-w-64 truncate">{m.description}</td>
              <td><button className="text-red-600" onClick={() => confirmAction('Bakım kaydı silinsin mi?') && del.mutate(m.id)}><Trash2 className="size-4" /></button></td>
            </tr>
          ))}
        </Table>
      )}
    </>
  )
}

/* ============================ ŞANTİYE & MÜŞTERİ ============================ */
export function SitesPage() {
  const [tab, setTab] = useState<'sites' | 'customers'>('sites')
  return (
    <div>
      <PageHeader title="Şantiyeler ve müşteriler" />
      <Tabs value={tab} onChange={setTab} items={[{ value: 'sites', label: 'Şantiyeler / işler' }, { value: 'customers', label: 'Müşteriler' }]} />
      {tab === 'sites' ? <SiteList /> : <CustomerList />}
    </div>
  )
}

function SiteList() {
  const [status, setStatus] = useState('Active')
  const [form, setForm] = useState<{ site?: Site } | null>(null)
  const q = useQuery({ queryKey: ['sites', status], queryFn: () => api.get<Paged<Site>>('/sites', { status, pageSize: 100 }) })
  return (
    <>
      <div className="mb-4 flex flex-wrap gap-2">
        <Select size="sm" className="w-auto min-w-36" value={status} onChange={(e) => setStatus(e.target.value)} placeholder="Tümü" options={options(L.siteStatus)} />
        <Button onClick={() => setForm({})}><Plus className="size-4" /> Şantiye ekle</Button>
      </div>
      {q.isLoading ? <Spinner /> : !q.data?.items.length ? <Empty text="Şantiye yok." /> : (
        <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
          {q.data.items.map((s) => (
            <Card key={s.id} onClick={() => setForm({ site: s })} className="p-3">
              <div className="flex justify-between gap-2"><div className="font-semibold">{s.name}</div><Badge tone={s.status === 'Active' ? 'green' : 'gray'}>{label(L.siteStatus, s.status)}</Badge></div>
              <div className="text-sm text-stone-500">{s.customerName ?? 'Müşteri yok'}{s.address ? ` · ${s.address}` : ''}</div>
              <div className="mt-1 text-sm text-stone-600">
                {[s.dumpSite ? `Döküm: ${s.dumpSite}` : null, s.pricePerTrip ? `${tl(s.pricePerTrip)}/sefer` : null, s.startDate ? `Başlangıç ${dateTr(s.startDate)}` : null].filter(Boolean).join(' · ')}
              </div>
            </Card>
          ))}
        </div>
      )}
      {form && <SiteForm site={form.site} onClose={() => setForm(null)} />}
    </>
  )
}

function SiteForm({ site, onClose }: { site?: Site; onClose: () => void }) {
  const { data: lk } = useLookups()
  const [f, setF] = useState({
    name: site?.name ?? '', customerId: site?.customerId ?? '', address: site?.address ?? '', status: site?.status ?? 'Active',
    startDate: site?.startDate ?? '', endDate: site?.endDate ?? '', dumpSite: site?.dumpSite ?? '', pricePerTrip: numStr(site?.pricePerTrip), notes: site?.notes ?? '',
  })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const save = useAction(() => {
    const body = { ...f, customerId: f.customerId || null, address: f.address || null, startDate: f.startDate || null, endDate: f.endDate || null, dumpSite: f.dumpSite || null, pricePerTrip: parseNum(f.pricePerTrip), notes: f.notes || null }
    return site ? api.put(`/sites/${site.id}`, body) : api.post('/sites', body)
  }, { success: 'Şantiye kaydedildi', invalidate: MD, onSuccess: onClose })
  const del = useAction(() => api.del(`/sites/${site!.id}`), { success: 'Silindi', invalidate: MD, onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={site ? 'Şantiye' : 'Şantiye ekle'} description="Kayıtlar şantiyeye bağlanır; şantiye kârlılığı ve müşteri hakedişi buradan çıkar."
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" disabled={!f.name.trim()} loading={save.isPending} onClick={() => save.mutate(undefined)}>Kaydet</Button>
        {site && <Button variant="ghost" className="text-red-600" onClick={() => confirmAction('Şantiye silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Ad *" className="col-span-2"><Input value={f.name} onChange={set('name')} placeholder="Örn: Kadıköy temel kazısı" /></Field>
        <Field label="Müşteri"><Select value={f.customerId} onChange={set('customerId')} placeholder="—" options={(lk?.customers ?? []).map((c) => ({ value: c.id, label: c.name }))} /></Field>
        <Field label="Durum"><Select value={f.status} onChange={set('status')} options={options(L.siteStatus)} /></Field>
        <Field label="Adres" className="col-span-2"><Input value={f.address} onChange={set('address')} /></Field>
        <Field label="Başlangıç"><Input type="date" value={f.startDate} onChange={set('startDate')} /></Field>
        <Field label="Bitiş"><Input type="date" value={f.endDate} onChange={set('endDate')} /></Field>
        <Field label="Döküm sahası"><Input value={f.dumpSite} onChange={set('dumpSite')} /></Field>
        <Field label="Sefer başı fiyat (TL)" hint="Seferle çalışan kamyonlarda kamyonun kendi fiyatının yerine geçer"><NumInput value={f.pricePerTrip} onChange={set('pricePerTrip')} /></Field>
        <Field label="Not" className="col-span-2"><Textarea value={f.notes} onChange={set('notes')} /></Field>
      </div>
    </Sheet>
  )
}

function CustomerList() {
  const [form, setForm] = useState<{ c?: Customer } | null>(null)
  const q = useQuery({ queryKey: ['customers'], queryFn: () => api.get<Paged<Customer>>('/customers', { pageSize: 100 }) })
  return (
    <>
      <Button className="mb-4" onClick={() => setForm({})}><Plus className="size-4" /> Müşteri ekle</Button>
      {q.isLoading ? <Spinner /> : !q.data?.items.length ? <Empty text="Müşteri yok." /> : (
        <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
          {q.data.items.map((c) => (
            <Card key={c.id} onClick={() => setForm({ c })} className="p-3">
              <div className="font-semibold">{c.name}</div>
              <div className="text-sm text-stone-500">{c.contactName || '—'}</div>
              <div className="text-xs text-stone-500">{c.activeSiteCount} aktif şantiye</div>
            </Card>
          ))}
        </div>
      )}
      {form && <CustomerForm c={form.c} onClose={() => setForm(null)} />}
    </>
  )
}

function CustomerForm({ c, onClose }: { c?: Customer; onClose: () => void }) {
  const [f, setF] = useState({ name: c?.name ?? '', contactName: c?.contactName ?? '', taxNumber: c?.taxNumber ?? '', notes: c?.notes ?? '' })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const save = useAction(() => {
    const body = { name: f.name, contactName: f.contactName || null, taxNumber: f.taxNumber || null, notes: f.notes || null }
    return c ? api.put(`/customers/${c.id}`, body) : api.post('/customers', body)
  }, { success: 'Müşteri kaydedildi', invalidate: MD, onSuccess: onClose })
  const del = useAction(() => api.del(`/customers/${c!.id}`), { success: 'Silindi', invalidate: MD, onSuccess: onClose })
  return (
    <Sheet open onClose={onClose} title={c ? 'Müşteri' : 'Müşteri ekle'} description="Şantiyeleri müşteriye bağlayarak hakediş dökümü alabilirsiniz."
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" disabled={!f.name.trim()} loading={save.isPending} onClick={() => save.mutate(undefined)}>Kaydet</Button>
        {c && <Button variant="ghost" className="text-red-600" onClick={() => confirmAction('Müşteri silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="space-y-3">
        <Field label="Firma / kişi adı *"><Input value={f.name} onChange={set('name')} /></Field>
        <div className="grid grid-cols-2 gap-3">
          <Field label="Yetkili"><Input value={f.contactName} onChange={set('contactName')} /></Field>
          <Field label="Vergi no"><Input value={f.taxNumber} onChange={set('taxNumber')} /></Field>
        </div>
        <Field label="Not"><Textarea value={f.notes} onChange={set('notes')} /></Field>
      </div>
    </Sheet>
  )
}

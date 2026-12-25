import { useState, type ReactNode } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { AlertTriangle, Check, ChevronRight, Printer, RotateCcw, Wallet } from 'lucide-react'
import { api } from '../../lib/api'
import { useAction, useLookups } from '../../lib/hooks'
import { dateTr, L, label, num, options, parseNum, presetRange, tl, todayIso, type Range } from '../../lib/format'
import type { Settlement, SettlementDue, SettlementDueList, SettlementItems, SettlementReport } from '../../lib/types'
import { Badge, Button, Card, confirmAction, cx, Empty, ErrorBox, Field, FormSection, Input, NumInput, PageHeader, RangePicker, Select, Sheet, Spinner, Stat, Table, Tabs, Textarea, Toggle } from '../../components/ui'
import { CustomNote } from '../../components/CustomAmount'
import { toast } from '../../components/toast'

const INVALIDATE = ['settlements', 'worklogs', 'fuel', 'expenses', 'payments', 'reports', 'dashboard', 'driver-dashboard']
const period = (from: string, to: string) => `${dateTr(from, from.slice(0, 4) !== to.slice(0, 4))} – ${dateTr(to)}`

export function SettlementsPage() {
  const [tab, setTab] = useState<'due' | 'paid'>('due')
  const [range, setRange] = useState<Range>(presetRange('month'))
  return (
    <div>
      <PageHeader title="Hesap kapatma" subtitle={tab === 'due' ? 'Seçtiğiniz dönem için kime ne kadar ödeyeceksiniz' : 'Kime, hangi dönem için ne kadar ödediniz'}
        actions={tab === 'paid' ? <Button variant="secondary" onClick={() => window.print()}><Printer className="size-4" /> Yazdır</Button> : undefined} />
      <Tabs value={tab} onChange={setTab} items={[{ value: 'due', label: 'Ödenecekler' }, { value: 'paid', label: 'Yapılan ödemeler' }]} />
      <div className="mb-4"><RangePicker value={range} onChange={setRange} presets={['week', 'month', 'lastMonth', 'year']} /></div>
      {tab === 'due' ? <DueTab range={range} /> : <PaidTab range={range} />}
    </div>
  )
}

/* ====================== ÖDENECEKLER ====================== */
function DueTab({ range }: { range: Range }) {
  const [sp, setSp] = useSearchParams()
  const [selected, setSelected] = useState<string | null>(sp.get('driverId'))
  const q = useQuery({
    queryKey: ['settlements', 'due', range], staleTime: 0, placeholderData: keepPreviousData,
    queryFn: () => api.get<SettlementDueList>('/settlements/due', { from: range.from, to: range.to }),
  })
  const close = () => { setSelected(null); if (sp.has('driverId')) setSp({}, { replace: true }) }
  const d = q.data
  return (
    <>
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !d!.drivers.length ? <Empty text="Henüz operatör yok." /> : (
        <>
          <div className="mb-4 grid grid-cols-2 gap-2 sm:max-w-xl">
            <Stat label="Ödenecek toplam" value={tl(d!.totalDue)} sub={`${d!.dueDriverCount} operatör`} tone={d!.totalDue > 0 ? 'warn' : 'good'} />
            <Stat label="Bu dönem için ödenen" value={tl(d!.totalAlreadyPaid)} />
          </div>
          <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
            {d!.drivers.map((x) => <DueCard key={x.driverId} d={x} onClick={() => setSelected(x.driverId)} />)}
          </div>
        </>
      )}
      {selected && <SettleSheet driverId={selected} range={range} onClose={close} />}
    </>
  )
}

function DueCard({ d, onClick }: { d: SettlementDue; onClick: () => void }) {
  const paid = !d.hasOpenItems && !!d.lastPaidDate
  return (
    <Card onClick={onClick} className="flex flex-col gap-3">
      <div className="flex items-start justify-between gap-2">
        <div className="min-w-0">
          <div className="truncate font-semibold">{d.driverName}</div>
          <div className="text-xs text-stone-500">{label(L.employment, d.employmentType)}</div>
        </div>
        {paid ? <Badge tone="green"><Check className="size-3" />Ödendi</Badge> : d.netAmount < 0 ? <Badge>Avans fazlası</Badge> : d.hasOpenItems ? <Badge tone="amber">Ödenmedi</Badge> : <Badge>Kayıt yok</Badge>}
      </div>
      <div>
        <div className="text-xs text-stone-500">{paid ? 'Bu dönem için ödenen' : d.netAmount < 0 ? 'Fazla verilmiş avans' : 'Verilecek'}</div>
        <div className={cx('tabular font-display text-2xl font-extrabold', paid && 'text-emerald-700')}>{tl(paid ? d.alreadyPaidAmount : Math.abs(d.netAmount))}</div>
      </div>
      <div className="text-xs leading-relaxed text-stone-500">
        {d.hasOpenItems && <div>{[
          d.workLogCount > 0 && `${d.workDays} gün · ${num(d.workHours)} sa`,
          d.salaryAmount > 0 && `maaş ${tl(d.salaryAmount)}`,
          d.reimbursementAmount > 0 && `cepten masraf ${tl(d.reimbursementAmount)}`,
          d.deductedAmount > 0 && `${tl(d.deductedAmount)} avans düşüldü`,
        ].filter(Boolean).join(' · ')}</div>}
        {paid && <div>{dateTr(d.lastPaidDate)} tarihinde ödendi</div>}
        {!paid && d.alreadyPaidAmount > 0 && <div>Bu dönem için daha önce {tl(d.alreadyPaidAmount)} ödendi</div>}
        {d.hasPrevious && !d.includesPrevious && d.previousNet !== 0 && <div className="font-medium text-amber-700">Önceki dönemden {tl(d.previousNet)} kapatılmamış</div>}
        {d.pendingCount > 0 && <div className="font-medium text-amber-700">{d.pendingCount} kayıt onay bekliyor</div>}
      </div>
      <div className="mt-auto flex items-center gap-1 text-sm font-semibold text-brand-600">{d.netAmount > 0 ? 'Dökümü gör ve öde' : 'Dökümü gör'} <ChevronRight className="size-4" /></div>
    </Card>
  )
}

/** Tutarın nasıl çıktığını gösteren satır. */
function Line({ label: l, sub, amount, minus, strong }: { label: string; sub?: ReactNode; amount: number; minus?: boolean; strong?: boolean }) {
  return (
    <div className={cx('flex items-baseline justify-between gap-3 py-1.5', strong && 'mt-1 border-t border-stone-200 pt-2.5')}>
      <div className="min-w-0"><div className={cx('text-sm', strong && 'font-bold')}>{l}</div>{sub && <div className="text-xs text-stone-500">{sub}</div>}</div>
      <div className={cx('tabular shrink-0', strong ? 'font-display text-lg font-extrabold' : 'text-sm font-semibold', minus && 'text-red-600')}>{minus ? '−' : ''}{tl(amount)}</div>
    </div>
  )
}

function Notice({ children }: { children: ReactNode }) {
  return <div className="flex gap-2 rounded-[10px] border border-amber-200 bg-amber-50 p-3 text-[13px] leading-snug text-amber-700"><AlertTriangle className="mt-0.5 size-4 shrink-0" /><div>{children}</div></div>
}

function SettleSheet({ driverId, range, onClose }: { driverId: string; range: Range; onClose: () => void }) {
  const [includePrevious, setIncludePrevious] = useState<boolean | null>(null)
  const [includeLater, setIncludeLater] = useState(false)
  const [extraOpen, setExtraOpen] = useState(false)
  const [f, setF] = useState({ extra: '', reason: '', date: todayIso(), method: 'Cash', note: '' })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))

  const q = useQuery({
    queryKey: ['settlements', 'due', range, driverId, includePrevious, includeLater], staleTime: 0, placeholderData: keepPreviousData,
    queryFn: () => api.get<SettlementDue>(`/settlements/due/${driverId}`, { from: range.from, to: range.to, includePrevious: includePrevious === null ? undefined : String(includePrevious), includeLater }),
  })
  const d = q.data
  const extra = extraOpen ? parseNum(f.extra) ?? 0 : 0
  const total = (d?.netAmount ?? 0) + extra

  const pay = useAction(() => api.post('/settlements', {
    driverId, from: range.from, to: range.to, includePrevious: d!.includesPrevious, includeLater, expectedNetAmount: d!.netAmount,
    extraAmount: extra, extraReason: extra > 0 ? f.reason : null, paidDate: f.date, method: f.method, note: f.note || null,
  }), { success: 'Ödeme kaydedildi, kayıtlar ödendi olarak işaretlendi', invalidate: INVALIDATE, onSuccess: onClose })

  const submit = () => {
    if (extraOpen && parseNum(f.extra) == null) return toast.error('Ek ödeme tutarını girin ya da ek ödemeyi kapatın')
    if (extra < 0) return toast.error('Ek ödeme negatif olamaz')
    if (extra > 0 && !f.reason.trim()) return toast.error('Ek ödemenin sebebini yazın')
    pay.mutate(undefined)
  }
  const canPay = !!d && !q.isFetching && total >= 0 && (d.hasOpenItems || extra > 0)

  return (
    <Sheet open onClose={onClose} title={d?.driverName ?? 'Hesap kapatma'} wide description={d ? `${period(d.periodFrom, d.periodTo)} dönemi. Ödediğinizde bu dökümdeki kayıtlar "Ödendi" olur.` : undefined}
      footer={d && <Button className="w-full" size="lg" disabled={!canPay} loading={pay.isPending} onClick={submit}><Wallet className="size-4" /> {total > 0 ? `${tl(total)} ödedim` : 'Hesabı kapat'}</Button>}>
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : (
        <div className="space-y-4">
          <FormSection title="Hesap">
            {d!.workLogCount > 0 && <Line label="Puantaj ücreti" sub={`${d!.workDays} gün · ${num(d!.workHours)} saat · ${d!.workLogCount} kayıt`} amount={d!.workAmount} />}
            {d!.salaryAmount > 0 && <Line label="Aylık maaş" sub={d!.periodTo > todayIso() ? `${dateTr(d!.periodTo)} gününe kadar, henüz gelmemiş günler dahil` : 'Dönemin ödenmemiş günleri'} amount={d!.salaryAmount} />}
            {d!.reimbursementAmount > 0 && <Line label="Cebinden ödediği yakıt ve masraf" sub="Operatöre geri ödenecek" amount={d!.reimbursementAmount} />}
            {d!.bonusAmount > 0 && <Line label="Prim" amount={d!.bonusAmount} />}
            {d!.deductedAmount > 0 && <Line label="Avans, kesinti ve önceki ödemeler" sub="Verilecek tutardan düşülür" amount={d!.deductedAmount} minus />}
            {extra > 0 && <Line label="Ek ödeme" sub={f.reason || 'Sebebini aşağıya yazın'} amount={extra} />}
            {!d!.hasOpenItems && extra <= 0 && <p className="text-sm text-stone-500">Bu dönemde ödenmemiş kayıt yok.{d!.alreadyPaidAmount > 0 && ` Daha önce ${tl(d!.alreadyPaidAmount)} ödendi (${dateTr(d!.lastPaidDate)}).`}</p>}
            {(d!.hasOpenItems || extra > 0) && <Line label={total < 0 ? 'Fazla verilmiş avans' : 'Verilecek'} amount={Math.abs(total)} strong />}
            {d!.directPaidAmount > 0 && <p className="mt-2 text-xs text-stone-500">Bu dönemin puantajlarına ayrıca {tl(d!.directPaidAmount)} ödenmiş; yukarıdaki tutardan zaten düşüldü.</p>}
            {d!.companyPaidCount > 0 && <p className="mt-2 text-xs text-stone-500">Şirketin ödediği {d!.companyPaidCount} yakıt/masraf ({tl(d!.companyPaidAmount)}) hesaba katılmadı; operatöre borç oluşturmaz.</p>}
          </FormSection>

          {total < 0 && <Notice>Verilen avans, bu dönemin hakedişinden fazla. Ödenecek bir şey yok; dönemi sonraki puantajları da kapsayacak şekilde seçip birlikte kapatabilirsiniz.</Notice>}
          {d!.pendingCount > 0 && <Notice>{d!.pendingCount} kayıt henüz onaylanmadı. Öderseniz onaylanmış sayılırlar.</Notice>}
          {d!.missingRateCount > 0 && <Notice>{d!.missingRateCount} puantajın ücreti tanımlı değil, 0 TL sayılıyor. Ödemeden önce puantajı düzeltip ücretini girin.</Notice>}

          {(d!.hasPrevious || d!.laterDeductions !== 0) && (
            <FormSection title="Dönem dışında kalanlar">
              {d!.hasPrevious && <Toggle checked={d!.includesPrevious} onChange={setIncludePrevious} label={`Önceki dönemden kalanları da kapat (${tl(d!.previousNet)})`} hint={`${dateTr(range.from)} öncesinde ödendi olarak işaretlenmemiş kayıtlar ve avanslar.`} />}
              {d!.laterDeductions !== 0 && <Toggle checked={includeLater} onChange={setIncludeLater} label={`Dönemden sonra verilenleri de düş (${tl(d!.laterDeductions)})`} hint={`${dateTr(range.to)} sonrasında girilmiş avans ve ödemeler.`} />}
            </FormSection>
          )}

          <FormSection title="Ödeme">
            <div className="grid grid-cols-2 gap-3">
              <Field label="Ödeme tarihi"><Input type="date" value={f.date} max={todayIso()} onChange={set('date')} /></Field>
              <Field label="Yöntem"><Select value={f.method} onChange={set('method')} options={options({ Cash: 'Nakit', BankTransfer: 'Havale/EFT' })} /></Field>
            </div>
            <div className="mt-3 rounded-[10px] border border-stone-200 p-3">
              <Toggle checked={extraOpen} onChange={setExtraOpen} label="Ek ödeme ekle" hint="Kaydı olmayan bir sebeple fazladan para veriyorsanız. Tutarı ve sebebi raporda ayrıca görünür." />
              {extraOpen && (
                <div className="mt-2 grid gap-3 sm:grid-cols-[160px_1fr]">
                  <Field label="Ek tutar (TL) *"><NumInput value={f.extra} onChange={set('extra')} placeholder="2000" /></Field>
                  <Field label="Sebebi *"><Input value={f.reason} maxLength={300} onChange={set('reason')} placeholder="Örn: Hafta sonu nakliyeye yardım etti" /></Field>
                </div>
              )}
            </div>
            <Field label="Not" className="mt-3"><Textarea value={f.note} maxLength={500} onChange={set('note')} /></Field>
          </FormSection>

          <ItemsView items={d!.items} />
        </div>
      )}
    </Sheet>
  )
}

/** Kapanan/kapanacak kayıtların dökümü. */
function ItemsView({ items }: { items: SettlementItems }) {
  const pending = <Badge tone="amber">Onay bekliyor</Badge>
  return (
    <div className="space-y-4">
      {items.workLogs.length > 0 && (
        <div>
          <div className="eyebrow mb-2 text-brand-600">Puantajlar</div>
          <Table head={['Tarih', 'Saat', 'Ücret', 'Tutar', 'Makine', 'Şantiye']}>
            {items.workLogs.map((w) => (
              <tr key={w.id} className="tabular">
                <td>{dateTr(w.date, false)} {w.isPending && pending}</td><td>{num(w.hours)}{w.overtimeHours > 0 && <span className="text-xs text-stone-500"> ({num(w.overtimeHours)} fm)</span>}</td>
                <td>{w.payType === 'Undefined' ? 'Tanımsız' : `${tl(w.payRate)}${L.payUnit[w.payType]}`}</td><td className="font-semibold">{tl(w.amount)}{w.alreadyPaid > 0 && <div className="text-xs font-normal text-stone-500">{tl(w.alreadyPaid)} önceden ödendi</div>}<CustomNote normal={w.normalCost} /></td><td>{w.machineName ?? '—'}</td><td>{w.siteName ?? '—'}</td>
              </tr>
            ))}
          </Table>
        </div>
      )}
      {items.reimbursements.length > 0 && (
        <div>
          <div className="eyebrow mb-2 text-brand-600">Cebinden ödedikleri</div>
          <Table head={['Tarih', 'Tür', 'Tutar', 'Açıklama']}>
            {items.reimbursements.map((r) => (
              <tr key={r.id} className="tabular"><td>{dateTr(r.date, false)} {r.isPending && pending}</td><td>{r.recordType === 'FuelEntry' ? 'Yakıt' : label(L.expenseCategory, r.category)}</td><td className="font-semibold">{tl(r.amount)}</td><td>{r.description ?? '—'}</td></tr>
            ))}
          </Table>
        </div>
      )}
      {items.payments.length > 0 && (
        <div>
          <div className="eyebrow mb-2 text-brand-600">Avans, prim ve kesintiler</div>
          <Table head={['Tarih', 'Tür', 'Tutar', 'Açıklama']}>
            {items.payments.map((p) => (
              <tr key={p.id} className="tabular"><td>{dateTr(p.date, false)}</td><td>{label(L.driverPaymentType, p.type)}</td><td className={cx('font-semibold', p.type !== 'Bonus' && 'text-red-600')}>{p.type !== 'Bonus' && '−'}{tl(p.amount)}</td><td>{p.description ?? '—'}</td></tr>
            ))}
          </Table>
        </div>
      )}
    </div>
  )
}

/* ====================== YAPILAN ÖDEMELER ====================== */
function PaidTab({ range }: { range: Range }) {
  const { data: lk } = useLookups()
  const [driverId, setDriverId] = useState('')
  const [detail, setDetail] = useState<string | null>(null)
  const q = useQuery({
    queryKey: ['settlements', 'report', range, driverId], staleTime: 0, placeholderData: keepPreviousData,
    queryFn: () => api.get<SettlementReport>('/settlements', { from: range.from, to: range.to, driverId }),
  })
  const r = q.data
  return (
    <div className="space-y-4">
      <Select size="sm" className="sm:max-w-64" value={driverId} onChange={(e) => setDriverId(e.target.value)} placeholder="Tüm operatörler" options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} />
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !r!.drivers.length ? <Empty text="Bu tarihler arasında yapılmış ödeme yok." /> : (
        <>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
            <Stat label="Toplam verilen" value={tl(r!.totalAmount)} />
            <Stat label="Hesap kapatma" value={tl(r!.settlementAmount)} sub={`${r!.settlements.length} ödeme`} />
            <Stat label="İçindeki ek ödeme" value={tl(r!.extraAmount)} />
            <Stat label="Ayrıca verilen" value={tl(r!.otherAmount)} sub="avans vb." />
          </div>
          <Table head={['Operatör', 'Toplam', 'Hesap kapatma', 'İçindeki ek', 'Avans vb.']}>
            {r!.drivers.map((x) => (
              <tr key={x.driverId} className="tabular"><td className="font-medium">{x.driverName}</td><td className="font-bold">{tl(x.totalAmount)}</td><td>{tl(x.settlementAmount)}</td><td>{x.extraAmount > 0 ? tl(x.extraAmount) : '—'}</td><td>{x.otherAmount > 0 ? tl(x.otherAmount) : '—'}</td></tr>
            ))}
          </Table>
          <p className="text-xs text-stone-500">Tarihler ödemenin yapıldığı güne göredir.</p>
          <div className="space-y-2">
            {r!.settlements.map((s) => (
              <Card key={s.id} onClick={() => setDetail(s.id)} className="p-3.5">
                <div className="flex items-baseline justify-between gap-3">
                  <div className="truncate font-semibold">{s.driverName}</div>
                  <div className="tabular shrink-0 text-lg font-bold">{tl(s.paidAmount)}</div>
                </div>
                <div className="text-sm text-stone-600">{period(s.periodFrom, s.periodTo)} dönemi için</div>
                <div className="text-xs text-stone-500">{dateTr(s.paidDate)} tarihinde · {label(L.paymentMethod, s.method)} · {s.workLogCount} puantaj</div>
                {s.extraAmount > 0 && <div className="mt-2 rounded-[10px] bg-brand-50 px-3 py-2 text-[13px] text-brand-700"><b className="tabular">+{tl(s.extraAmount)}</b> ek ödeme dahil: {s.extraReason}</div>}
              </Card>
            ))}
          </div>
        </>
      )}
      {detail && <SettlementSheet id={detail} onClose={() => setDetail(null)} />}
    </div>
  )
}

function SettlementSheet({ id, onClose }: { id: string; onClose: () => void }) {
  const q = useQuery({ queryKey: ['settlements', 'detail', id], queryFn: () => api.get<Settlement>(`/settlements/${id}`) })
  const undo = useAction(() => api.del(`/settlements/${id}`), { success: 'Ödeme geri alındı, kayıtlar yeniden ödenmedi oldu', invalidate: INVALIDATE, onSuccess: onClose })
  const s = q.data
  return (
    <Sheet open onClose={onClose} wide cancelText="Kapat" title={s ? `${s.driverName} · ${tl(s.paidAmount)}` : 'Ödeme'}
      description={s ? `${period(s.periodFrom, s.periodTo)} dönemi · ${dateTr(s.paidDate)} tarihinde ödendi · ${label(L.paymentMethod, s.method)}` : undefined}
      footer={s && <Button variant="ghost" className="w-full text-red-600" loading={undo.isPending}
        onClick={() => confirmAction(`${s.driverName} için ${tl(s.paidAmount)} ödeme geri alınsın mı? Bu dökümdeki kayıtlar yeniden "Ödenmedi" olur.`) && undo.mutate(undefined)}><RotateCcw className="size-4" /> Ödemeyi geri al</Button>}>
      {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : (
        <div className="space-y-4">
          <FormSection title="Hesap">
            {s!.workLogCount > 0 && <Line label="Puantaj ücreti" sub={`${s!.workDays} gün · ${num(s!.workHours)} saat · ${s!.workLogCount} kayıt`} amount={s!.workAmount} />}
            {s!.salaryAmount > 0 && <Line label="Aylık maaş" amount={s!.salaryAmount} />}
            {s!.reimbursementAmount > 0 && <Line label="Cebinden ödediği yakıt ve masraf" amount={s!.reimbursementAmount} />}
            {s!.bonusAmount > 0 && <Line label="Prim" amount={s!.bonusAmount} />}
            {s!.deductedAmount > 0 && <Line label="Avans, kesinti ve önceki ödemeler" amount={s!.deductedAmount} minus />}
            {s!.extraAmount > 0 && <Line label="Ek ödeme" sub={s!.extraReason} amount={s!.extraAmount} />}
            <Line label="Ödenen" amount={s!.paidAmount} strong />
            {s!.note && <p className="mt-2 text-sm text-stone-600">Not: {s!.note}</p>}
          </FormSection>
          {s!.items && <ItemsView items={s!.items} />}
        </div>
      )}
    </Sheet>
  )
}

import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { Plus, Trash2 } from 'lucide-react'
import { api } from '../../lib/api'
import { useAction, useLookups } from '../../lib/hooks'
import { dateTr, L, label, numStr, options, parseNum, presetRange, tl, todayIso } from '../../lib/format'
import type { CustomerBalances, CustomerPayment, CustomerPaymentSummary, PagedWithSummary } from '../../lib/types'
import { Badge, Button, Card, confirmAction, cx, DirtyContext, Empty, ErrorBox, Field, Input, NumInput, PageHeader, Pager, RangePicker, Select, Sheet, Spinner, Stat, Textarea } from '../../components/ui'
import { toast } from '../../components/toast'

/** Müşterilerden alınan ödemeler ve peşinatlar. */
export function CustomerPaymentsPage() {
  const { data: lk } = useLookups()
  const [range, setRange] = useState(presetRange('month'))
  const [customerId, setCustomerId] = useState('')
  const [type, setType] = useState('')
  const [page, setPage] = useState(1)
  const [form, setForm] = useState<{ p?: CustomerPayment } | null>(null)
  const q = useQuery({
    queryKey: ['customer-payments', range, customerId, type, page],
    queryFn: () => api.get<PagedWithSummary<CustomerPayment, CustomerPaymentSummary>>('/customerpayments', { startDate: range.from, endDate: range.to, customerId, type, pageNumber: page, pageSize: 50 }),
    placeholderData: keepPreviousData,
  })
  const balances = useQuery({ queryKey: ['reports', 'customers', range], queryFn: () => api.get<CustomerBalances>('/reports/customers', { from: range.from, to: range.to }) })
  const s = q.data?.summary
  const rows = (balances.data?.customers ?? []).filter((c) => !customerId || c.customerId === customerId)
  const receivable = rows.reduce((a, c) => a + Math.max(0, c.closingBalance), 0)

  return (
    <div>
      <PageHeader title="Müşteri ödemeleri" subtitle="Müşterilerden aldığınız ödemeler ve peşinatlar"
        actions={<Button onClick={() => setForm({})}><Plus className="size-4" /> Ödeme / peşinat al</Button>} />
      <div className="mb-4 space-y-2">
        <RangePicker value={range} onChange={(r) => { setRange(r); setPage(1) }} />
        <div className="flex flex-wrap gap-2">
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={customerId} onChange={(e) => { setCustomerId(e.target.value); setPage(1) }} placeholder="Tüm müşteriler" options={(lk?.customers ?? []).map((c) => ({ value: c.id, label: c.name }))} />
          <Select size="sm" className="sm:w-auto sm:min-w-44" value={type} onChange={(e) => { setType(e.target.value); setPage(1) }} placeholder="Ödeme ve peşinat" options={options(L.customerPaymentType)} />
        </div>
      </div>
      {s && (
        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-4">
          <Stat label="Alınan toplam" value={tl(s.totalAmount)} sub={`${s.count} kayıt`} />
          <Stat label="Peşinat" value={tl(s.advanceAmount)} />
          <Stat label="İş ödemesi" value={tl(s.totalAmount - s.advanceAmount)} />
          <Stat label="Alınacak" value={tl(receivable)} sub="dönem sonunda" tone={receivable > 0 ? 'warn' : 'good'} />
        </div>
      )}
      <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-6 lg:grid-cols-[minmax(0,1fr)_340px]">
        <div>
          {q.isLoading ? <Spinner /> : q.error ? <ErrorBox error={q.error} /> : !q.data!.page.items.length ? <Empty text="Bu aralıkta müşteri ödemesi yok." /> : (
            <div className="space-y-2">
              {q.data!.page.items.map((p) => (
                <Card key={p.id} onClick={() => setForm({ p })} className="flex items-center justify-between gap-3 p-3">
                  <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2 font-semibold">{p.customerName}{p.type === 'Advance' && <Badge tone="blue">Peşinat</Badge>}</div>
                    <div className="truncate text-sm text-stone-500">{[dateTr(p.date), p.siteName ?? 'Tüm işler', label(L.paymentMethod, p.method), p.description].filter(Boolean).join(' · ')}</div>
                  </div>
                  <div className="tabular shrink-0 font-bold text-emerald-700">{tl(p.amount)}</div>
                </Card>
              ))}
              <Pager page={page} totalPages={q.data!.page.totalPages} total={q.data!.page.totalCount} onChange={setPage} />
            </div>
          )}
        </div>
        <aside>
          <div className="eyebrow mb-2 text-brand-600">Müşteri hesapları</div>
          {balances.isLoading ? <Spinner /> : !rows.length ? <Empty text="Bu dönemde hareket yok." /> : (
            <div className="divide-y divide-stone-100 rounded-[14px] border border-stone-200 bg-white shadow-card">
              {rows.map((c) => (
                <div key={c.customerId ?? 'none'} className="flex items-center justify-between gap-3 px-4 py-3">
                  <div className="min-w-0">
                    <div className="truncate text-sm font-semibold">{c.customerName}</div>
                    <div className="text-xs text-stone-500">{tl(c.billed)} iş · {tl(c.advanceReceived + c.paymentReceived)} alındı</div>
                  </div>
                  <div className="shrink-0 text-right">
                    <div className={cx('tabular text-sm font-bold', c.closingBalance > 0 ? 'text-amber-700' : 'text-emerald-700')}>{tl(Math.abs(c.closingBalance))}</div>
                    <div className="text-xs text-stone-500">{c.closingBalance > 0 ? 'alacağınız' : c.closingBalance < 0 ? 'peşinatı var' : 'kapandı'}</div>
                  </div>
                </div>
              ))}
            </div>
          )}
          <Link to="/reports?tab=statement" className="mt-3 inline-block text-sm font-semibold text-brand-600">Hakediş dökümü ve Excel →</Link>
        </aside>
      </div>
      {form && <CustomerPaymentForm p={form.p} defaultCustomerId={customerId} onClose={() => setForm(null)} />}
    </div>
  )
}

function TypePicker({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  return (
    <DirtyContext.Consumer>{(markDirty) => (
      <div className="flex rounded-full bg-cream-deep p-1 text-sm">
        {(['Payment', 'Advance'] as const).map((t) => (
          <button key={t} type="button" onClick={() => { if (t !== value) { markDirty?.(); onChange(t) } }}
            className={cx('h-9 flex-1 rounded-full transition', value === t ? 'bg-olive-800 font-semibold text-cream' : 'text-stone-600')}>{t === 'Payment' ? 'İş ödemesi' : 'Peşinat'}</button>
        ))}
      </div>
    )}</DirtyContext.Consumer>
  )
}

function CustomerPaymentForm({ p, defaultCustomerId, onClose }: { p?: CustomerPayment; defaultCustomerId?: string; onClose: () => void }) {
  const { data: lk } = useLookups()
  const [f, setF] = useState({
    customerId: p?.customerId ?? defaultCustomerId ?? '', siteId: p?.siteId ?? '', date: p?.date ?? todayIso(), type: p?.type ?? 'Payment',
    amount: numStr(p?.amount), method: p?.method ?? 'BankTransfer', description: p?.description ?? '',
  })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const inv = ['customer-payments', 'reports', 'dashboard']
  const save = useAction(() => {
    const body = { ...f, siteId: f.siteId || null, amount: parseNum(f.amount), description: f.description || null }
    return p ? api.put(`/customerpayments/${p.id}`, body) : api.post('/customerpayments', body)
  }, { success: f.type === 'Advance' ? 'Peşinat kaydedildi' : 'Ödeme kaydedildi', invalidate: inv, onSuccess: onClose })
  const del = useAction(() => api.del(`/customerpayments/${p!.id}`), { success: 'Silindi', invalidate: inv, onSuccess: onClose })
  const submit = () => {
    if (!f.customerId) return toast.error('Müşteri seçin')
    if (!parseNum(f.amount)) return toast.error('Tutar girin')
    save.mutate(undefined)
  }
  const sites = (lk?.allSites ?? []).filter((s) => s.customerId === f.customerId)
  return (
    <Sheet open onClose={onClose} title={p ? 'Müşteri ödemesini düzenle' : 'Müşteriden ödeme al'} description="Hakediş dökümünde yapılan işin tutarından düşülür."
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>
        {p && <Button variant="ghost" className="text-red-600" aria-label="Ödemeyi sil" loading={del.isPending} onClick={() => confirmAction('Müşteri ödemesi silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="space-y-4">
        <div>
          <TypePicker value={f.type} onChange={(v) => setF((s) => ({ ...s, type: v as typeof s.type }))} />
          <p className="mt-2 text-[13px] text-stone-500">{f.type === 'Advance' ? 'Peşinat: iş yapılmadan önce alınan para. İş yapıldıkça tutarından düşülür; iş peşinatı geçmediyse fark müşterinin alacağı görünür.' : 'Yapılmış işin parası.'}</p>
        </div>
        <div className="grid grid-cols-2 gap-3">
          <Field label="Müşteri *" className="col-span-2"><Select value={f.customerId} searchable onChange={(e) => setF((s) => ({ ...s, customerId: e.target.value, siteId: '' }))} placeholder="Seçin" options={(lk?.customers ?? []).map((c) => ({ value: c.id, label: c.name }))} /></Field>
          <Field label="Şantiye" className="col-span-2" hint="Belli bir işe aitse seçin; seçmezseniz müşterinin tüm işlerine sayılır."><Select value={f.siteId} onChange={set('siteId')} disabled={!f.customerId} placeholder="Tüm işler" options={sites.map((s) => ({ value: s.id, label: s.isActive ? s.name : `${s.name} (kapalı)` }))} /></Field>
          <Field label="Tutar (TL) *"><NumInput value={f.amount} onChange={set('amount')} className="text-lg" /></Field>
          <Field label="Tarih"><Input type="date" value={f.date} onChange={set('date')} /></Field>
          <Field label="Yöntem" className="col-span-2"><Select value={f.method} onChange={set('method')} options={options({ BankTransfer: 'Havale/EFT', Cash: 'Nakit', CompanyCard: 'Kart' })} /></Field>
          <Field label="Açıklama" className="col-span-2"><Textarea value={f.description} onChange={set('description')} placeholder="Çek no, fatura no..." /></Field>
        </div>
      </div>
    </Sheet>
  )
}

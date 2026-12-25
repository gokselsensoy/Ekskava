import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Trash2 } from 'lucide-react'
import { api } from '../lib/api'
import { useAction, useLookups } from '../lib/hooks'
import { dateTr, hours, L, num, numStr, options, parseNum, tl, todayIso } from '../lib/format'
import type { DriverPayment, PayableWorkLog } from '../lib/types'
import { Button, confirmAction, cx, Field, FormSection, Input, NumInput, Select, Sheet, Spinner, Textarea } from './ui'
import { CustomNote } from './CustomAmount'
import { toast } from './toast'

const canAllocate = (type: string) => type === 'Advance' || type === 'Salary'
const round = (v: number) => Math.round(v * 100) / 100

/**
 * Operatöre ödeme girişi. Ödeme bir veya birden çok puantaja sayılabilir; tutar yetmezse
 * eskiden yeniye doldurulur ve son puantaj "kısmen ödendi" kalır.
 */
export function PaymentForm({ p, defaultDriverId, workLogId, onClose }: { p?: DriverPayment; defaultDriverId?: string; workLogId?: string; onClose: () => void }) {
  const { data: lk } = useLookups()
  const [f, setF] = useState({
    driverId: p?.driverId ?? defaultDriverId ?? '', date: p?.date ?? todayIso(), type: p?.type ?? (workLogId ? 'Salary' : 'Advance'),
    amount: numStr(p?.amount), method: p?.method ?? 'Cash', description: p?.description ?? '',
  })
  const [selected, setSelected] = useState<string[]>(() => p?.allocations.map((a) => a.workLogId) ?? (workLogId ? [workLogId] : []))
  // Kayıtlı ödemenin dağılımı, tutar veya seçim değişene kadar aynen korunur.
  const [saved, setSaved] = useState<Record<string, number> | null>(() => (p?.allocations.length ? Object.fromEntries(p.allocations.map((a) => [a.workLogId, a.amount])) : null))
  const [autoAmount, setAutoAmount] = useState(!p)
  const [typeTouched, setTypeTouched] = useState(!!p || !!workLogId)
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))

  const linkable = canAllocate(f.type)
  const q = useQuery({
    queryKey: ['open-worklogs', f.driverId, p?.id],
    queryFn: () => api.get<PayableWorkLog[]>('/driverpayments/open-worklogs', { driverId: f.driverId, paymentId: p?.id }),
    enabled: !!f.driverId, staleTime: 0,
  })
  const logs = useMemo(() => q.data ?? [], [q.data])
  const chosen = linkable ? logs.filter((l) => selected.includes(l.id)) : []
  const chosenTotal = round(chosen.reduce((s, l) => s + l.remaining, 0))
  const amount = autoAmount && chosen.length ? chosenTotal : parseNum(f.amount) ?? 0
  const amountText = autoAmount && chosen.length ? numStr(chosenTotal) : f.amount

  const alloc: Record<string, number> = {}
  let left = amount
  for (const l of chosen) {
    alloc[l.id] = saved ? saved[l.id] ?? 0 : round(Math.max(0, Math.min(l.remaining, left)))
    left = round(left - alloc[l.id])
  }

  const pick = (ids: string[]) => {
    if (!autoAmount && !parseNum(f.amount)) setAutoAmount(true)
    setSelected(ids)
    setSaved(null)
    if (!typeTouched && ids.length) setF((s) => ({ ...s, type: 'Salary' }))
  }
  const toggle = (id: string) => pick(selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id])

  const inv = ['payments', 'reports', 'driver-dashboard', 'settlements', 'worklogs', 'worklog-payments', 'open-worklogs', 'dashboard']
  const save = useAction(() => {
    const body = {
      ...f, amount, description: f.description || null,
      allocations: chosen.filter((l) => alloc[l.id] > 0).map((l) => ({ workLogId: l.id, amount: alloc[l.id] })),
    }
    return p ? api.put(`/driverpayments/${p.id}`, body) : api.post('/driverpayments', body)
  }, { success: 'Ödeme kaydedildi', invalidate: inv, onSuccess: onClose })
  const del = useAction(() => api.del(`/driverpayments/${p!.id}`), { success: 'Silindi', invalidate: inv, onSuccess: onClose })
  const submit = () => {
    if (!f.driverId) return toast.error('Operatör seçin')
    if (!amount) return toast.error('Tutar girin')
    if (f.driverId && q.isLoading) return toast.error('Puantajlar yükleniyor, bir saniye bekleyin')
    save.mutate(undefined)
  }

  return (
    <Sheet open onClose={onClose} title={p ? 'Ödemeyi düzenle' : 'Operatöre ödeme'} description="Hangi puantajların parasını verdiğinizi seçin; tamamını ya da bir kısmını ödeyebilirsiniz."
      footer={<div className="flex gap-2">
        <Button className="flex-1" size="lg" loading={save.isPending} onClick={submit}>{amount ? `${tl(amount)} kaydet` : 'Kaydet'}</Button>
        {p && <Button variant="ghost" className="text-red-600" aria-label="Ödemeyi sil" loading={del.isPending} onClick={() => confirmAction(p.allocations.length ? 'Ödeme silinsin mi? Bağlı puantajlar yeniden "ödenmedi" olur.' : 'Ödeme silinsin mi?') && del.mutate(undefined)}><Trash2 className="size-4" /></Button>}
      </div>}>
      <div className="space-y-4">
        <Field label="Operatör *"><Select value={f.driverId} disabled={!!workLogId} onChange={(e) => { set('driverId')(e); setSelected([]); setSaved(null) }} placeholder="Seçin" options={(lk?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} /></Field>

        {f.driverId && linkable && (
          <FormSection title="Hangi puantajlar?" hint="Seçmezseniz genel avans/ödeme olarak kalır ve hesap kapatırken düşülür.">
            {q.isLoading ? <Spinner className="py-4" /> : !logs.length ? <p className="text-sm text-stone-500">Ödenmemiş puantajı yok.</p> : (
              <>
                <div className="mb-2 flex justify-between text-[13px]">
                  <span className="text-stone-500">{logs.length} ödenmemiş puantaj</span>
                  <button type="button" className="font-semibold text-brand-600" onClick={() => pick(chosen.length === logs.length ? [] : logs.map((l) => l.id))}>{chosen.length === logs.length ? 'Seçimi kaldır' : 'Tümünü seç'}</button>
                </div>
                <div className="max-h-64 divide-y divide-stone-100 overflow-y-auto rounded-[10px] border border-stone-200">
                  {logs.map((l) => {
                    const on = selected.includes(l.id)
                    return (
                      <label key={l.id} className={cx('flex cursor-pointer items-center gap-3 px-3 py-2.5', on && 'bg-brand-50')}>
                        <input type="checkbox" className="size-5 shrink-0 accent-olive-800" checked={on} onChange={() => toggle(l.id)} />
                        <span className="min-w-0 flex-1">
                          <span className="block text-sm font-semibold">{dateTr(l.date)}</span>
                          <span className="block truncate text-xs text-stone-500">{[l.machineName, l.siteName, l.hours ? hours(l.hours) : null, l.tripCount ? `${num(l.tripCount)} sefer` : null].filter(Boolean).join(' · ')}</span>
                        </span>
                        <span className="tabular shrink-0 text-right text-sm">
                          <span className="block font-semibold">{tl(l.remaining)}</span>
                          <CustomNote normal={l.normalCost} />
                          {on ? <span className={cx('block text-xs', alloc[l.id] < l.remaining ? 'text-amber-700' : 'text-emerald-700')}>{alloc[l.id] < l.remaining ? `${tl(alloc[l.id])} ödeniyor` : 'tamamı ödeniyor'}</span>
                            : l.paidAmount > 0 && <span className="block text-xs text-stone-500">{tl(l.paidAmount)} ödenmiş</span>}
                        </span>
                      </label>
                    )
                  })}
                </div>
              </>
            )}
          </FormSection>
        )}

        <FormSection title="Ödeme">
          <div className="grid grid-cols-2 gap-3">
            <Field label="Tutar (TL) *" hint={chosen.length ? `Seçilenlerin kalanı: ${tl(chosenTotal)}. Bir kısmını ödüyorsanız tutarı değiştirin.` : undefined} className="col-span-2">
              <NumInput value={amountText} className="text-lg" onChange={(e) => { setAutoAmount(false); setSaved(null); set('amount')(e) }} />
            </Field>
            <Field label="Tür"><Select value={f.type} onChange={(e) => { setTypeTouched(true); set('type')(e) }} options={options(L.driverPaymentType)} /></Field>
            <Field label="Yöntem"><Select value={f.method} onChange={set('method')} options={options({ Cash: 'Nakit', BankTransfer: 'Havale/EFT', CompanyCard: 'Şirket kartı' })} /></Field>
            <Field label="Tarih" className="col-span-2 sm:col-span-1"><Input type="date" value={f.date} onChange={set('date')} /></Field>
            <Field label="Açıklama" className="col-span-2"><Textarea value={f.description} onChange={set('description')} /></Field>
          </div>
          {chosen.length > 0 && left > 0 && <p className="mt-3 rounded-[10px] bg-amber-50 p-3 text-sm text-amber-700">{tl(left)} hiçbir puantaja sayılmıyor; avans gibi kalır ve hesap kapatırken düşülür.</p>}
          {!linkable && <p className="mt-3 text-xs text-stone-500">{f.type === 'Bonus' ? 'Prim operatörün alacağını artırır.' : f.type === 'Deduction' ? 'Kesinti operatörün alacağını azaltır.' : 'Cebinden ödediği yakıt/masrafın iadesi.'} Puantaja bağlanmaz.</p>}
        </FormSection>
      </div>
    </Sheet>
  )
}

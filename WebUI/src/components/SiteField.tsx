import { useState } from 'react'
import { Plus } from 'lucide-react'
import { api } from '../lib/api'
import { useAuth } from '../lib/auth'
import { useAction, useLookups } from '../lib/hooks'
import { parseNum } from '../lib/format'
import { Button, Field, FormSection, Input, NumInput, Select, Sheet } from './ui'
import { toast } from './toast'

/** Şantiye seçimi; yöneticide listede yoksa pop-up ile müşteri/şantiye eklenir ve yeni kayıt seçilir. */
export function SiteField({ value, onChange, onAdd, label = 'Şantiye / iş', className }: { value: string; onChange: (id: string) => void; onAdd: () => void; label?: string; className?: string }) {
  const { isManager } = useAuth()
  const { data: lk } = useLookups()
  const site = lk?.sites.find((s) => s.id === value)
  return (
    <div className={className}>
      <Field label={label} hint={site?.customerName ? `Müşteri: ${site.customerName}` : undefined}>
        <Select value={value} onChange={(e) => onChange(e.target.value)} placeholder="Seçin" searchable
          options={(lk?.sites ?? []).map((s) => ({ value: s.id, label: s.customerName ? `${s.name} · ${s.customerName}` : s.name }))} />
      </Field>
      {isManager && (
        <button type="button" onClick={onAdd} className="mt-2 inline-flex h-9 items-center gap-1.5 rounded-full border border-dashed border-brand-400 px-3.5 text-[13px] font-semibold text-brand-700 transition hover:bg-brand-50">
          <Plus className="size-4" /> Listede yok, yeni müşteri / şantiye ekle
        </button>
      )}
    </div>
  )
}

const NEW = '__new'
/** Formun ÜSTÜNDE açılan küçük pop-up; Sheet'in dışında (kardeş olarak) render edilmelidir. */
export function QuickSiteSheet({ onClose, onCreated }: { onClose: () => void; onCreated: (siteId: string) => void }) {
  const { data: lk, refetch } = useLookups()
  const hasCustomers = !!lk?.customers.length
  const [f, setF] = useState({ customerId: hasCustomers ? '' : NEW, newCustomerName: '', name: '', pricePerTrip: '' })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => setF((s) => ({ ...s, [k]: e.target.value }))
  const isNew = f.customerId === NEW
  const save = useAction(async () => {
    const id = await api.post<string>('/sites', {
      name: f.name.trim(), customerId: isNew ? null : f.customerId || null, newCustomerName: isNew ? f.newCustomerName.trim() : null,
      pricePerTrip: parseNum(f.pricePerTrip), status: 'Active',
    })
    await refetch() // yeni şantiye seçilmeden önce listede olsun
    return id
  }, { success: 'Şantiye eklendi ve seçildi', invalidate: ['sites', 'customers', 'dashboard'], onSuccess: (id) => { onCreated(id); onClose() } })
  const submit = () => {
    if (isNew && !f.newCustomerName.trim()) return toast.error('Müşteri adını yazın')
    if (!f.name.trim()) return toast.error('Şantiye adını yazın')
    save.mutate(undefined)
  }
  return (
    <Sheet open onClose={onClose} title="Müşteri / şantiye ekle" description="Kaydedince puantajınıza kaldığınız yerden devam edersiniz, yeni şantiye seçili gelir."
      footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>Ekle ve seç</Button>}>
      <div className="space-y-4">
        <FormSection title="Müşteri">
          <div className="space-y-3">
            {hasCustomers && (
              <Field label="Kimin işi?">
                <Select value={f.customerId} onChange={set('customerId')} placeholder="— Müşterisiz —" searchable
                  options={[{ value: NEW, label: '+ Yeni müşteri' }, ...(lk?.customers ?? []).map((c) => ({ value: c.id, label: c.name }))]} />
              </Field>
            )}
            {isNew && <Field label="Yeni müşterinin adı *"><Input value={f.newCustomerName} onChange={set('newCustomerName')} maxLength={200} placeholder="Firma ya da kişi adı" /></Field>}
          </div>
        </FormSection>
        <FormSection title="Şantiye / iş">
          <div className="space-y-3">
            <Field label="Şantiye adı *"><Input value={f.name} onChange={set('name')} maxLength={200} placeholder="Örn: Kadıköy temel kazısı" /></Field>
            <Field label="Sefer başı fiyat (TL)" hint="İsteğe bağlı. Bu şantiyede seferle çalışan kamyonlar için kamyonun kendi fiyatının yerine geçer."><NumInput value={f.pricePerTrip} onChange={set('pricePerTrip')} /></Field>
          </div>
        </FormSection>
      </div>
    </Sheet>
  )
}

import { useCallback, useEffect, useId, useRef, useState, type ButtonHTMLAttributes, type ChangeEvent, type InputHTMLAttributes, type ReactNode, type TextareaHTMLAttributes } from 'react'
import { AlertTriangle, ChevronLeft, ChevronRight, Loader2, X } from 'lucide-react'
import { presetLabels, presetRange, type Range, type RangePreset } from '../lib/format'
import { cx } from '../lib/cx'
import { DateInput, DirtyContext, FieldLabelContext, RangeButton } from './pickers'

export { cx }
export { DirtyContext, Select } from './pickers'

/* ---------- Butonlar ---------- */
type BtnVariant = 'primary' | 'secondary' | 'ghost' | 'danger' | 'success'
const btn: Record<BtnVariant, string> = {
  primary: 'bg-gold text-stone-900 hover:brightness-105',
  secondary: 'bg-white text-stone-900 ring-1 ring-stone-300 hover:ring-stone-400',
  ghost: 'text-stone-700 hover:bg-stone-200/60',
  danger: 'bg-red-600 text-white hover:brightness-110',
  success: 'bg-olive-800 text-cream hover:bg-olive-700',
}
export function Button({ variant = 'primary', loading, className, children, size = 'md', ...p }:
  ButtonHTMLAttributes<HTMLButtonElement> & { variant?: BtnVariant; loading?: boolean; size?: 'sm' | 'md' | 'lg' }) {
  const sz = size === 'sm' ? 'h-9 px-4 text-sm' : size === 'lg' ? 'h-13 px-6 text-base' : 'h-11 px-5 text-sm'
  return (
    <button
      {...p}
      disabled={p.disabled || loading}
      className={cx('inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-full font-semibold transition active:scale-[0.98] disabled:cursor-not-allowed disabled:opacity-60', sz, btn[variant], className)}
    >
      {loading && <Loader2 className="size-4 animate-spin" />}
      {children}
    </button>
  )
}

/* ---------- Form alanları ---------- */
export function Field({ label, hint, error, children, className }: { label: string; hint?: ReactNode; error?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <FieldLabelContext.Provider value={label}>
      <label className={cx('block min-w-0', className)}>
        <span className="mb-1.5 block text-[13px] font-semibold text-stone-800">
          {label.endsWith('*') ? <>{label.slice(0, -1).trimEnd()} <span className="text-red-500">*</span></> : label}
        </span>
        {children}
        {error ? <span className="mt-1.5 block text-xs font-medium leading-snug text-red-600">{error}</span>
          : hint && <span className="mt-1.5 block text-xs leading-snug text-stone-500">{hint}</span>}
      </label>
    </FieldLabelContext.Provider>
  )
}
const inputCls = 'block w-full h-[46px] rounded-[10px] border border-stone-300 bg-white px-3.5 text-stone-900 outline-none transition focus:border-brand-400 focus:shadow-[0_0_0_3px_rgba(201,168,76,0.18)] disabled:bg-stone-100'
/** type="date" verilirse YUI tarzı takvim açılır; diğer türler normal input. */
export function Input(p: InputHTMLAttributes<HTMLInputElement>) {
  if (p.type === 'date') {
    return <DateInput value={String(p.value ?? '')} min={p.min as string | undefined} max={p.max as string | undefined} disabled={p.disabled} required={p.required}
      className={p.className} onChange={p.onChange as ((e: ChangeEvent<HTMLInputElement>) => void) | undefined} />
  }
  return <input {...p} className={cx(inputCls, p.type === 'time' && 'tabular', p.className)} />
}
export const NumInput = (p: InputHTMLAttributes<HTMLInputElement>) => <input inputMode="decimal" autoComplete="off" {...p} className={cx(inputCls, 'tabular', p.className)} />
export const Textarea = (p: TextareaHTMLAttributes<HTMLTextAreaElement>) => <textarea rows={2} {...p} className={cx(inputCls, 'h-auto py-2.5', p.className)} />

/** Pop-up içindeki formu bölümlere ayırır: başlık + açıklama + alanlar. */
export function FormSection({ title, hint, children, className }: { title: string; hint?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <section className={cx('rounded-[14px] border border-stone-200 bg-white p-4', className)}>
      <div className="mb-3">
        <div className="eyebrow text-brand-600">{title}</div>
        {hint && <div className="mt-0.5 text-xs text-stone-500">{hint}</div>}
      </div>
      {children}
    </section>
  )
}
export function Toggle({ checked, onChange, label, hint }: { checked: boolean; onChange: (v: boolean) => void; label: string; hint?: string }) {
  return (
    <label className="flex cursor-pointer items-start gap-3 py-1">
      <input type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} className="mt-1 size-5 accent-olive-800" />
      <span>
        <span className="block text-sm font-medium">{label}</span>
        {hint && <span className="block text-xs text-stone-500">{hint}</span>}
      </span>
    </label>
  )
}

/* ---------- Yerleşim ---------- */
export function Card({ children, className, onClick }: { children: ReactNode; className?: string; onClick?: () => void }) {
  return <div onClick={onClick} className={cx('rounded-[14px] border border-stone-200 bg-white p-4 shadow-card', onClick && 'cursor-pointer transition hover:border-stone-300 active:bg-stone-50', className)}>{children}</div>
}
export function PageHeader({ title, subtitle, actions }: { title: string; subtitle?: ReactNode; actions?: ReactNode }) {
  return (
    <div className="mb-5 flex flex-wrap items-end justify-between gap-3">
      <div className="min-w-0">
        {subtitle && <div className="text-[13px] text-stone-500">{subtitle}</div>}
        <h1 className="text-2xl font-extrabold sm:text-[26px]">{title}</h1>
      </div>
      {actions && <div className="flex flex-wrap gap-2">{actions}</div>}
    </div>
  )
}
export function Stat({ label, value, sub, tone = 'default', onClick }: { label: string; value: ReactNode; sub?: ReactNode; tone?: 'default' | 'warn' | 'danger' | 'good'; onClick?: () => void }) {
  const t = { default: 'bg-white border-stone-200', warn: 'border-amber-200 bg-amber-50', danger: 'border-red-200 bg-red-50', good: 'border-emerald-200 bg-emerald-50' }[tone]
  const lc = { default: 'text-brand-600', warn: 'text-amber-700', danger: 'text-red-600', good: 'text-emerald-600' }[tone]
  return (
    <div onClick={onClick} className={cx('rounded-[14px] border p-3.5 shadow-card', t, onClick && 'cursor-pointer transition hover:border-stone-300 active:opacity-80')}>
      <div className={cx('flex items-start justify-between gap-1 text-[11px] font-bold uppercase leading-tight tracking-[0.08em]', lc)}>{label}{onClick && <ChevronRight className="-mr-1 -mt-px size-4 shrink-0 opacity-60 print:hidden" />}</div>
      <div className="tabular mt-1 font-display text-xl font-bold tracking-tight">{value}</div>
      {sub && <div className="text-xs text-stone-500">{sub}</div>}
    </div>
  )
}
export function Badge({ children, tone = 'gray' }: { children: ReactNode; tone?: 'gray' | 'green' | 'amber' | 'red' | 'blue' }) {
  const t = { gray: 'bg-stone-100 text-stone-700 ring-stone-200', green: 'bg-emerald-100 text-emerald-700 ring-emerald-200', amber: 'bg-amber-100 text-amber-700 ring-amber-200', red: 'bg-red-100 text-red-700 ring-red-200', blue: 'bg-brand-50 text-brand-700 ring-brand-200' }[tone]
  return <span className={cx('inline-flex items-center gap-1 whitespace-nowrap rounded-full px-2 py-0.5 text-xs font-semibold ring-1 ring-inset', t)}>{children}</span>
}
export function Spinner({ className }: { className?: string }) {
  return <div className={cx('flex justify-center py-10 text-stone-400', className)}><Loader2 className="size-7 animate-spin" /></div>
}
export function Empty({ text, action }: { text: string; action?: ReactNode }) {
  return <div className="rounded-[14px] border border-dashed border-stone-300 bg-white/50 p-8 text-center text-stone-500">{text}{action && <div className="mt-3">{action}</div>}</div>
}
export function ErrorBox({ error }: { error: unknown }) {
  return <div className="rounded-[10px] bg-red-100 p-4 text-sm text-red-600">{(error as Error)?.message ?? 'Bir hata oluştu.'}</div>
}

/** Açık pop-up'lar; Escape yalnızca en üsttekini kapatır. */
const sheetStack: string[] = []

/**
 * Pop-up: mobilde alttan açılan sayfa, masaüstünde ortalanmış pencere.
 * Başlık + açıklama üstte, içerik ortada kayar, butonlar altta sabit ve kenarlardan boşluklu.
 * footer verilirse soluna otomatik "Vazgeç" eklenir (noCancel ile kapatılır).
 * İçinde bir alan değiştirildiyse dışarı tıklama, Escape, X ve Vazgeç önce onay ister. Alanlar kendiliğinden
 * izlenir; değer koddan değişiyorsa (ör. hızlı ekleme) `dirty` verilir.
 */
export function Sheet({ open, onClose, title, description, children, footer, wide, noCancel, cancelText = 'Vazgeç', dirty }: {
  open: boolean; onClose: () => void; title: string; description?: ReactNode; children: ReactNode; footer?: ReactNode
  wide?: boolean; noCancel?: boolean; cancelText?: string; dirty?: boolean
}) {
  const titleId = useId()
  const dialog = useRef<HTMLDivElement>(null)
  const pressedOutside = useRef(false)
  const [touched, setTouched] = useState(false)
  const [asking, setAsking] = useState(false)
  const markDirty = useCallback(() => setTouched(true), [])
  const requestClose = () => { if (touched || dirty) setAsking(true); else onClose() }

  const onEscape = useRef(() => {})
  useEffect(() => { onEscape.current = () => { if (asking) setAsking(false); else requestClose() } })
  useEffect(() => {
    if (!open) return
    const prev = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    sheetStack.push(titleId)
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape' && sheetStack.at(-1) === titleId) onEscape.current() }
    window.addEventListener('keydown', onKey)
    return () => {
      document.body.style.overflow = prev
      sheetStack.splice(sheetStack.lastIndexOf(titleId), 1)
      window.removeEventListener('keydown', onKey)
    }
  }, [open, titleId])
  if (!open) return null
  return (
    <div className="fixed inset-0 z-50 flex animate-[fade-in_.15s_ease-out] items-end justify-center bg-olive-950/50 backdrop-blur-[2px] sm:items-center sm:p-6"
      // Metin seçerken fareyi dışarıda bırakmak kapatma sayılmaz: basış da dışarıda olmalı.
      onMouseDown={(e) => { pressedOutside.current = e.target === e.currentTarget }}
      onClick={(e) => { e.stopPropagation(); if (e.target === e.currentTarget && pressedOutside.current) requestClose() }}>
      <div role="dialog" aria-modal="true" aria-labelledby={titleId} ref={dialog}
        className={cx('relative flex max-h-[94dvh] w-full animate-[sheet-up_.22s_ease-out] flex-col overflow-hidden rounded-t-[24px] bg-cream shadow-[0_30px_80px_rgba(22,30,14,0.35)] sm:max-h-[88dvh] sm:animate-[pop-in_.16s_ease-out] sm:rounded-[22px]', wide ? 'sm:max-w-3xl' : 'sm:max-w-lg')}>
        <div className="shrink-0 border-b border-stone-200 bg-white px-5 pb-4 pt-2.5 sm:pt-5">
          <div className="mx-auto mb-3 h-1 w-10 rounded-full bg-stone-300 sm:hidden" />
          <div className="flex items-start gap-3">
            <div className="min-w-0 flex-1">
              <h2 id={titleId} className="text-[19px] font-extrabold leading-tight">{title}</h2>
              {description && <p className="mt-1 text-[13px] leading-snug text-stone-500">{description}</p>}
            </div>
            <button type="button" onClick={requestClose} className="grid size-9 shrink-0 place-items-center rounded-full bg-cream text-stone-500 transition hover:bg-cream-deep hover:text-stone-900" aria-label="Kapat"><X className="size-[18px]" /></button>
          </div>
        </div>
        <DirtyContext.Provider value={markDirty}>
          {/* Açılır listedeki arama kutusu gövdeye taşındığı için DOM'da bu pencerenin içinde değildir, sayılmaz. */}
          <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-5 py-5" onInput={(e) => { if (dialog.current?.contains(e.target as Node)) markDirty() }}>{children}</div>
        </DirtyContext.Provider>
        {footer && (
          <div className="shrink-0 border-t border-stone-200 bg-white px-5 pt-4" style={{ paddingBottom: 'max(1.25rem, env(safe-area-inset-bottom))' }}>
            <div className="flex items-center gap-2.5 [&_button]:h-12">
              {!noCancel && <Button variant="secondary" type="button" className="shrink-0 px-6" onClick={requestClose}>{cancelText}</Button>}
              <div className="min-w-0 flex-1">{footer}</div>
            </div>
          </div>
        )}
        {asking && (
          <div role="alertdialog" aria-modal="true" aria-label="İşlem bitmeden çıkmak istiyor musunuz?" className="absolute inset-0 z-10 grid animate-[fade-in_.12s_ease-out] place-items-center bg-olive-950/45 p-5">
            <div className="w-full max-w-sm rounded-[18px] bg-white p-5 shadow-xl">
              <div className="flex items-start gap-3">
                <span className="grid size-10 shrink-0 place-items-center rounded-full bg-amber-100 text-amber-700"><AlertTriangle className="size-5" /></span>
                <div>
                  <div className="font-bold">İşlem bitmeden çıkmak istiyor musunuz?</div>
                  <p className="mt-1 text-sm text-stone-600">Yazdıklarınız kaydedilmedi, çıkarsanız silinir.</p>
                </div>
              </div>
              <div className="mt-5 flex gap-2.5">
                <Button type="button" variant="secondary" className="flex-1" onClick={onClose}>Çık</Button>
                <Button type="button" className="flex-1" autoFocus onClick={() => setAsking(false)}>Devam et</Button>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}

/** Tarih aralığı seçici: hazır aralıklar + takvimden özel aralık. */
export function RangePicker<T extends Range>({ value, onChange, presets = ['week', 'month', 'lastMonth', 'year'] }: { value: T; onChange: (r: T) => void; presets?: RangePreset[] }) {
  const active = presets.find((p) => { const r = presetRange(p); return r.from === value.from && r.to === value.to })
  return (
    <div className="flex flex-wrap items-center gap-2">
      <div className="flex max-w-full gap-1 overflow-x-auto rounded-full bg-cream-deep p-1 [scrollbar-width:none]">
        {presets.map((p) => (
          <button key={p} type="button" onClick={() => onChange({ ...value, ...presetRange(p) })}
            className={cx('h-8 whitespace-nowrap rounded-full px-3.5 text-[13.5px] transition', active === p ? 'bg-olive-800 font-semibold text-cream' : 'font-medium text-stone-600 hover:text-stone-900')}>
            {presetLabels[p]}
          </button>
        ))}
      </div>
      <RangeButton from={value.from} to={value.to} onChange={(r) => onChange({ ...value, ...r })} />
    </div>
  )
}

export function Pager({ page, totalPages, onChange, total }: { page: number; totalPages: number; total: number; onChange: (p: number) => void }) {
  if (totalPages <= 1) return <div className="py-2 text-center text-xs text-stone-500">{total} kayıt</div>
  return (
    <div className="flex items-center justify-center gap-3 py-3 text-sm">
      <Button variant="secondary" size="sm" disabled={page <= 1} onClick={() => onChange(page - 1)}><ChevronLeft className="size-4" /></Button>
      <span className="tabular">{page} / {totalPages} <span className="text-stone-500">({total} kayıt)</span></span>
      <Button variant="secondary" size="sm" disabled={page >= totalPages} onClick={() => onChange(page + 1)}><ChevronRight className="size-4" /></Button>
    </div>
  )
}

export function Tabs<T extends string>({ value, onChange, items }: { value: T; onChange: (v: T) => void; items: { value: T; label: string; count?: number }[] }) {
  return (
    <div className="mb-4 flex gap-1 overflow-x-auto overflow-y-hidden border-b border-stone-200">
      {items.map((i) => (
        <button key={i.value} onClick={() => onChange(i.value)}
          className={cx('-mb-px whitespace-nowrap border-b-2 px-3 py-2 text-sm', value === i.value ? 'border-brand-400 font-semibold text-stone-900' : 'border-transparent text-stone-500')}>
          {i.label}{i.count ? <span className="ml-1 rounded-full bg-gold px-1.5 text-xs font-semibold text-stone-900">{i.count}</span> : null}
        </button>
      ))}
    </div>
  )
}

/** Basit tablo; mobilde yatay kaydırılır. */
export function Table({ head, children, foot }: { head: ReactNode[]; children: ReactNode; foot?: ReactNode }) {
  return (
    <div className="overflow-x-auto rounded-[14px] border border-stone-200 bg-white shadow-card">
      {/* Yana kaydırınca satırın kime/hangi güne ait olduğu görünsün diye ilk sütun yerinde kalır. */}
      <table className="w-full text-sm print:[&_*]:static! max-lg:[&_tr>*:first-child:not([colspan])]:sticky max-lg:[&_tr>*:first-child]:left-0 max-lg:[&_tr>*:first-child]:z-[1] max-lg:[&_tr>*:first-child:not([colspan])]:shadow-[1px_0_0_var(--color-stone-200)] max-lg:[&_tbody_tr>*:first-child]:bg-white max-lg:[&_thead_tr>*:first-child]:bg-stone-50 max-lg:[&_tfoot_tr>*:first-child]:bg-stone-50">
        <thead className="bg-stone-50 text-left text-[11px] uppercase tracking-[0.1em] text-stone-500">
          <tr>{head.map((h, i) => <th key={i} className="whitespace-nowrap px-3 py-2.5 font-bold">{h}</th>)}</tr>
        </thead>
        <tbody className="divide-y divide-stone-100 [&_td]:px-3 [&_td]:py-2 [&_td]:whitespace-nowrap">{children}</tbody>
        {foot && <tfoot className="bg-stone-50 font-semibold [&_td]:px-3 [&_td]:py-2 [&_td]:whitespace-nowrap">{foot}</tfoot>}
      </table>
    </div>
  )
}

export function confirmAction(text: string) {
  return window.confirm(text)
}

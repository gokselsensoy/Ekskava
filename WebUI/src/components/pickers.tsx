/*
 * Açılır liste (Select), tarih seçici (DateInput) ve tarih aralığı seçici (RangeButton).
 * YUI tasarımı: masaüstünde tetikleyicinin altında açılan panel, telefonda alttan açılan liste.
 * Panel body'ye taşınır (portal); pop-up içindeki kaydırmalı alanlarda kesilmez.
 */
import {
  createContext, useCallback, useContext, useEffect, useId, useLayoutEffect, useMemo, useRef, useState,
  type ChangeEvent, type KeyboardEvent as ReactKeyboardEvent, type ReactNode, type RefObject,
} from 'react'
import { createPortal } from 'react-dom'
import { CalendarDays, Check, ChevronDown, ChevronLeft, ChevronRight, Search, X } from 'lucide-react'
import { cx } from '../lib/cx'

/** Field bileşeni etiketini buradan paylaşır; seçiciler bunu başlık ve erişilebilir ad olarak kullanır. */
export const FieldLabelContext = createContext<string | undefined>(undefined)

/** Pop-up içindeki seçiciler "form değişti" bilgisini buradan bildirir (kapatırken uyarı için). */
export const DirtyContext = createContext<(() => void) | undefined>(undefined)

/** Eski <select>/<input> onChange imzasıyla uyumlu sahte olay. */
const fakeEvent = <T,>(value: string) => ({ target: { value }, currentTarget: { value } }) as unknown as ChangeEvent<T>

function useIsMobile() {
  const q = '(max-width: 640px)'
  const [m, setM] = useState(() => window.matchMedia(q).matches)
  useEffect(() => {
    const mq = window.matchMedia(q)
    const h = () => setM(mq.matches)
    mq.addEventListener('change', h)
    return () => mq.removeEventListener('change', h)
  }, [])
  return m
}

/* ---------------- Ortak açılır panel ---------------- */
function Popover({ anchor, open, onClose, title, children, footer, className }: {
  anchor: RefObject<HTMLElement | null>; open: boolean; onClose: () => void; title: string
  children: ReactNode; footer?: ReactNode; className?: string
}) {
  const mobile = useIsMobile()
  const panel = useRef<HTMLDivElement>(null)
  const [pos, setPos] = useState<{ top?: number; bottom?: number; left: number; minWidth: number } | null>(null)

  const place = useCallback(() => {
    const a = anchor.current, p = panel.current
    if (!a || !p) return
    const r = a.getBoundingClientRect()
    const h = p.offsetHeight, w = p.offsetWidth
    const below = window.innerHeight - r.bottom, above = r.top
    const left = Math.max(8, Math.min(r.left, window.innerWidth - w - 8))
    setPos(below < h + 12 && above > below
      ? { bottom: window.innerHeight - r.top + 6, left, minWidth: r.width }
      : { top: r.bottom + 6, left, minWidth: r.width })
  }, [anchor])

  useLayoutEffect(() => {
    if (!open || mobile) return
    place()
    window.addEventListener('resize', place)
    window.addEventListener('scroll', place, true)
    return () => { window.removeEventListener('resize', place); window.removeEventListener('scroll', place, true) }
  }, [open, mobile, place])

  useEffect(() => {
    if (!open) return
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.stopPropagation(); onClose(); anchor.current?.focus() } }
    const onDown = (e: PointerEvent) => {
      const t = e.target as Node
      if (!panel.current?.contains(t) && !anchor.current?.contains(t)) onClose()
    }
    window.addEventListener('keydown', onKey, true)
    if (!mobile) window.addEventListener('pointerdown', onDown, true)
    return () => { window.removeEventListener('keydown', onKey, true); window.removeEventListener('pointerdown', onDown, true) }
  }, [open, mobile, onClose, anchor])

  if (!open) return null
  if (mobile) {
    return createPortal(
      <div className="fixed inset-0 z-[70]">
        <div className="absolute inset-0 animate-[fade-in_.15s_ease-out] bg-olive-950/45" onClick={onClose} />
        <div ref={panel} role="dialog" aria-label={title}
          className="absolute inset-x-0 bottom-0 flex max-h-[85dvh] animate-[sheet-up_.22s_ease-out] flex-col rounded-t-[22px] bg-white shadow-2xl">
          <div className="mx-auto mt-2.5 h-1 w-10 rounded-full bg-stone-300" />
          <div className="flex items-center justify-between px-5 pb-2 pt-3">
            <strong className="font-display text-base">{title}</strong>
            <button type="button" onClick={onClose} aria-label="Kapat" className="grid size-8 place-items-center rounded-full bg-cream text-stone-500"><X className="size-4" /></button>
          </div>
          <div className={cx('min-h-0 flex-1 overflow-y-auto overscroll-contain px-3', className)}>{children}</div>
          <div className="px-4 pt-3" style={{ paddingBottom: 'max(1rem, env(safe-area-inset-bottom))' }}>{footer}</div>
        </div>
      </div>,
      document.body,
    )
  }
  return createPortal(
    <div ref={panel} role="dialog" aria-label={title}
      style={{ position: 'fixed', top: pos?.top, bottom: pos?.bottom, left: pos?.left ?? -9999, minWidth: pos?.minWidth, visibility: pos ? 'visible' : 'hidden' }}
      className="z-[70] max-w-[calc(100vw-16px)] animate-[pop-in_.14s_ease-out] rounded-[14px] border border-stone-200 bg-white shadow-[0_18px_40px_rgba(22,30,14,0.16),0_2px_6px_rgba(22,30,14,0.06)]">
      <div className={className}>{children}</div>
      {footer && <div className="border-t border-stone-200 px-3 py-3">{footer}</div>}
    </div>,
    document.body,
  )
}

/* ---------------- Tetikleyici görünümü ---------------- */
type Size = 'sm' | 'md'
const triggerCls = (size: Size, open: boolean, set: boolean, disabled?: boolean, inline?: boolean) => cx(
  'flex min-w-0 items-center', inline ? 'w-auto' : 'w-full', 'gap-2 border bg-white text-left transition outline-none',
  size === 'sm' ? 'h-10 rounded-xl px-3 text-[13.5px] font-semibold' : 'h-[46px] rounded-[10px] px-3.5',
  open ? 'border-brand-400 shadow-[0_0_0_3px_rgba(201,168,76,0.18)]' : set && size === 'sm' ? 'border-olive-800 bg-olive-800/5' : 'border-stone-300 hover:border-stone-400',
  'focus-visible:border-brand-400 focus-visible:shadow-[0_0_0_3px_rgba(201,168,76,0.18)]',
  disabled && 'cursor-not-allowed bg-stone-100 opacity-70',
)

/* ---------------- Select ---------------- */
export interface Option { value: string; label: string }
export function Select({ options, placeholder, value = '', onChange, disabled, className, size = 'md', label, searchable }: {
  options: Option[]; placeholder?: string; value?: string | number | readonly string[]; onChange?: (e: ChangeEvent<HTMLSelectElement>) => void
  disabled?: boolean; className?: string; size?: Size; label?: string; searchable?: boolean
}) {
  const markDirty = useContext(DirtyContext)
  const fieldLabel = useContext(FieldLabelContext)
  const title = (label ?? fieldLabel ?? placeholder ?? 'Seçin').replace(/\s*\*$/, '')
  const id = useId()
  const trigger = useRef<HTMLButtonElement>(null)
  const list = useRef<HTMLUListElement>(null)
  const [open, setOpen] = useState(false)
  const [q, setQ] = useState('')
  const val = String(value ?? '')
  const items = useMemo(() => (placeholder !== undefined ? [{ value: '', label: placeholder }, ...options] : options), [options, placeholder])
  const showSearch = searchable ?? options.length > 7
  const shown = useMemo(() => {
    const s = q.trim().toLocaleLowerCase('tr')
    return s ? items.filter((o) => o.label.toLocaleLowerCase('tr').includes(s)) : items
  }, [items, q])
  const [active, setActive] = useState(0)
  const selected = items.find((o) => o.value === val)

  const openList = () => {
    if (disabled) return
    setQ('')
    setActive(Math.max(0, items.findIndex((o) => o.value === val)))
    setOpen(true)
  }
  const close = useCallback(() => setOpen(false), [])
  const choose = (o: Option) => {
    setOpen(false)
    if (o.value !== val) { markDirty?.(); onChange?.(fakeEvent<HTMLSelectElement>(o.value)) }
    trigger.current?.focus()
  }
  useEffect(() => { list.current?.querySelector<HTMLElement>(`[data-i="${active}"]`)?.scrollIntoView({ block: 'nearest' }) }, [active, open])

  const onKey = (e: ReactKeyboardEvent) => {
    if (!open) {
      if (['ArrowDown', 'ArrowUp', 'Enter', ' '].includes(e.key)) { e.preventDefault(); openList() }
      return
    }
    if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => Math.min(shown.length - 1, a + 1)) }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => Math.max(0, a - 1)) }
    else if (e.key === 'Enter') { e.preventDefault(); if (shown[active]) choose(shown[active]) }
    else if (e.key === 'Tab') setOpen(false)
  }

  return (
    <div className={cx('relative min-w-0', className)}>
      <button ref={trigger} type="button" role="combobox" aria-haspopup="listbox" aria-expanded={open} aria-controls={`${id}-l`}
        aria-label={title} disabled={disabled} onClick={() => (open ? close() : openList())} onKeyDown={onKey}
        className={triggerCls(size, open, val !== '', disabled)}>
        <span className={cx('min-w-0 flex-1 truncate', (!selected || selected.value === '') && placeholder !== undefined && val === '' && size === 'md' && 'text-stone-400')}>
          {selected?.label ?? placeholder ?? 'Seçin'}
        </span>
        <ChevronDown className={cx('size-4 shrink-0 text-stone-500 transition-transform', open && 'rotate-180')} />
      </button>
      <Popover anchor={trigger} open={open} onClose={close} title={title} className="sm:p-1.5">
        <div onKeyDown={onKey}>
          {showSearch && (
            <div className="relative mb-1.5 sm:mb-1">
              <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-stone-400" />
              <input autoFocus={!('ontouchstart' in window)} value={q} onChange={(e) => { setQ(e.target.value); setActive(0) }} placeholder="Ara..."
                className="h-10 w-full rounded-[10px] border border-stone-200 bg-cream pl-9 pr-3 text-[15px] outline-none focus:border-brand-400 sm:text-sm" />
            </div>
          )}
          <ul ref={list} id={`${id}-l`} role="listbox" aria-label={title} tabIndex={-1}
            className="max-h-none overflow-y-auto overscroll-contain sm:max-h-72 sm:min-w-56 sm:max-w-[340px]"
           >
            {shown.length === 0 && <li className="px-3 py-6 text-center text-sm text-stone-500">Sonuç yok</li>}
            {shown.map((o, i) => {
              const sel = o.value === val
              return (
                <li key={o.value || '__empty'} data-i={i} role="option" aria-selected={sel}
                  onPointerEnter={() => setActive(i)} onClick={() => choose(o)}
                  className={cx('flex min-h-12 cursor-pointer select-none items-center gap-2.5 rounded-[10px] px-3 text-[15px] sm:min-h-[38px] sm:text-[13.5px]',
                    i === active && 'bg-cream', sel ? 'font-bold text-stone-900' : o.value === '' ? 'text-stone-500' : 'text-stone-800')}>
                  <span className="min-w-0 flex-1">{o.label}</span>
                  {sel && <Check className="size-4 shrink-0 text-olive-800" strokeWidth={2.6} />}
                </li>
              )
            })}
          </ul>
        </div>
      </Popover>
    </div>
  )
}

/* ---------------- Takvim ---------------- */
const pad = (n: number) => String(n).padStart(2, '0')
export const toIso = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const fromIso = (s: string) => { const [y, m, d] = s.split('-').map(Number); return new Date(y, m - 1, d) }
const MONTHS = Array.from({ length: 12 }, (_, i) => new Date(2024, i, 1).toLocaleDateString('tr-TR', { month: 'long' }))
const MONTHS_SHORT = Array.from({ length: 12 }, (_, i) => new Date(2024, i, 1).toLocaleDateString('tr-TR', { month: 'short' }))
const WEEKDAYS = ['Pt', 'Sa', 'Ça', 'Pe', 'Cu', 'Ct', 'Pz']
const addDays = (s: string, n: number) => { const d = fromIso(s); d.setDate(d.getDate() + n); return toIso(d) }
export const fmtDate = (s: string, withWeekday = true) => fromIso(s).toLocaleDateString('tr-TR', withWeekday ? { day: 'numeric', month: 'short', year: 'numeric', weekday: 'short' } : { day: 'numeric', month: 'short', year: 'numeric' })

function Calendar({ month, setMonth, value, from, to, hover, setHover, onPick, min, max }: {
  month: Date; setMonth: (d: Date) => void; value?: string; from?: string; to?: string; hover?: string | null
  setHover?: (s: string | null) => void; onPick: (s: string) => void; min?: string; max?: string
}) {
  const [view, setView] = useState<'days' | 'months'>('days')
  const today = toIso(new Date())
  const y = month.getFullYear(), m = month.getMonth()
  const cells = useMemo(() => {
    const first = new Date(y, m, 1)
    const offset = (first.getDay() + 6) % 7
    return Array.from({ length: 42 }, (_, i) => { const d = new Date(y, m, 1 - offset + i); return { iso: toIso(d), day: d.getDate(), inMonth: d.getMonth() === m } })
  }, [y, m])
  const end = to ?? (from && hover && hover > from ? hover : undefined)
  const out = (s: string) => (!!min && s < min) || (!!max && s > max)
  const shift = (n: number) => setMonth(view === 'days' ? new Date(y, m + n, 1) : new Date(y + n, m, 1))
  const nextDisabled = !!max && (view === 'days' ? toIso(new Date(y, m + 1, 1)) > max : `${y + 1}-01-01` > max)
  const prevDisabled = !!min && (view === 'days' ? toIso(new Date(y, m, 0)) < min : `${y - 1}-12-31` < min)

  return (
    <div className="w-full select-none sm:w-[296px]">
      <div className="mb-2 flex items-center justify-between">
        <button type="button" onClick={() => shift(-1)} disabled={prevDisabled} aria-label="Önceki" className="grid size-9 place-items-center rounded-full hover:bg-cream disabled:opacity-30"><ChevronLeft className="size-5" /></button>
        <button type="button" onClick={() => setView(view === 'days' ? 'months' : 'days')}
          className="flex items-center gap-1 rounded-full px-3 py-1.5 font-display text-[15px] font-bold capitalize hover:bg-cream">
          {view === 'days' ? `${MONTHS[m]} ${y}` : y}<ChevronDown className={cx('size-4 text-stone-500 transition', view === 'months' && 'rotate-180')} />
        </button>
        <button type="button" onClick={() => shift(1)} disabled={nextDisabled} aria-label="Sonraki" className="grid size-9 place-items-center rounded-full hover:bg-cream disabled:opacity-30"><ChevronRight className="size-5" /></button>
      </div>
      {view === 'months' ? (
        <div className="grid grid-cols-3 gap-1.5 pb-1">
          {MONTHS_SHORT.map((label, i) => {
            const dis = (!!max && toIso(new Date(y, i, 1)) > max) || (!!min && toIso(new Date(y, i + 1, 0)) < min)
            return (
              <button key={i} type="button" disabled={dis} onClick={() => { setMonth(new Date(y, i, 1)); setView('days') }}
                className={cx('h-11 rounded-xl text-sm font-semibold capitalize disabled:opacity-30', i === m ? 'bg-olive-800 text-cream' : 'hover:bg-cream')}>{label}</button>
            )
          })}
        </div>
      ) : (
        <div className="grid grid-cols-7" onPointerLeave={() => setHover?.(null)}>
          {WEEKDAYS.map((w) => <span key={w} className="pb-1.5 text-center text-[11.5px] font-bold text-stone-500">{w}</span>)}
          {cells.map((c) => {
            const dis = out(c.iso)
            const edge = c.iso === value || c.iso === from || c.iso === end
            const between = !!from && !!end && c.iso > from && c.iso < end
            const rangeStart = !!from && !!end && c.iso === from && end !== from
            const rangeEnd = !!from && !!end && c.iso === end && end !== from
            return (
              <button key={c.iso} type="button" disabled={dis} onClick={() => onPick(c.iso)} onPointerEnter={() => setHover?.(c.iso)}
                aria-label={fmtDate(c.iso)} aria-pressed={edge}
                className={cx('relative h-11 sm:h-[38px]',
                  between && 'bg-brand-400/15',
                  rangeStart && 'bg-[linear-gradient(90deg,transparent_50%,rgba(201,168,76,0.15)_50%)]',
                  rangeEnd && 'bg-[linear-gradient(90deg,rgba(201,168,76,0.15)_50%,transparent_50%)]')}>
                <span className={cx('tabular mx-auto grid size-10 place-items-center rounded-full text-[14px] transition sm:size-9 sm:text-[13.5px]',
                  edge ? 'bg-olive-800 font-bold text-cream' : dis ? 'text-stone-300' : c.inMonth ? 'text-stone-900 hover:bg-cream-deep' : 'text-stone-400 hover:bg-cream-deep',
                  c.iso === today && !edge && 'font-bold ring-[1.5px] ring-inset ring-brand-400')}>
                  {c.day}
                </span>
              </button>
            )
          })}
        </div>
      )}
    </div>
  )
}

/* ---------------- Tek tarih ---------------- */
export function DateInput({ value = '', onChange, min, max, disabled, required, placeholder = 'Tarih seçin', className, size = 'md' }: {
  value?: string; onChange?: (e: ChangeEvent<HTMLInputElement>) => void; min?: string; max?: string
  disabled?: boolean; required?: boolean; placeholder?: string; className?: string; size?: Size
}) {
  const markDirty = useContext(DirtyContext)
  const fieldLabel = useContext(FieldLabelContext)
  const title = (fieldLabel ?? 'Tarih').replace(/\s*\*$/, '')
  const clearable = !required && !(fieldLabel ?? '').trim().endsWith('*')
  const trigger = useRef<HTMLButtonElement>(null)
  const [open, setOpen] = useState(false)
  const [month, setMonth] = useState(() => fromIso(value || toIso(new Date())))
  const close = useCallback(() => setOpen(false), [])
  const pick = (s: string) => { setOpen(false); if (s !== value) { markDirty?.(); onChange?.(fakeEvent<HTMLInputElement>(s)) } trigger.current?.focus() }
  const today = toIso(new Date())
  const ok = (s: string) => (!min || s >= min) && (!max || s <= max)
  const quick = [{ l: 'Bugün', v: today }, { l: 'Dün', v: addDays(today, -1) }].filter((x) => ok(x.v))

  return (
    <div className={cx('relative min-w-0', className)}>
      <button ref={trigger} type="button" disabled={disabled} aria-haspopup="dialog" aria-expanded={open} aria-label={title}
        onClick={() => { if (!open) setMonth(fromIso(value || (max && today > max ? max : today))); setOpen(!open) }}
        className={triggerCls(size, open, !!value, disabled)}>
        <CalendarDays className={cx('size-[18px] shrink-0', value ? 'text-olive-800' : 'text-stone-400')} />
        <span className={cx('tabular min-w-0 flex-1 truncate', !value && 'text-stone-400')}>{value ? fmtDate(value) : placeholder}</span>
        <ChevronDown className={cx('size-4 shrink-0 text-stone-500 transition-transform', open && 'rotate-180')} />
      </button>
      <Popover anchor={trigger} open={open} onClose={close} title={title} className="px-1 sm:p-3"
        footer={(quick.length > 0 || (clearable && value)) && (
          <div className="flex gap-2">
            {quick.map((x) => (
              <button key={x.l} type="button" onClick={() => pick(x.v)}
                className={cx('h-10 flex-1 rounded-full border px-4 text-sm font-semibold sm:h-9', value === x.v ? 'border-olive-800 bg-olive-800 text-cream' : 'border-stone-300 hover:border-stone-400')}>{x.l}</button>
            ))}
            {clearable && value && <button type="button" onClick={() => pick('')} className="h-10 flex-1 rounded-full border border-stone-300 px-4 text-sm font-semibold text-red-600 sm:h-9">Temizle</button>}
          </div>
        )}>
        <Calendar month={month} setMonth={setMonth} value={value} onPick={pick} min={min} max={max} />
      </Popover>
    </div>
  )
}

/* ---------------- Tarih aralığı ---------------- */
export function RangeButton({ from, to, onChange, max }: { from: string; to: string; onChange: (r: { from: string; to: string }) => void; max?: string }) {
  const trigger = useRef<HTMLButtonElement>(null)
  const [open, setOpen] = useState(false)
  const [month, setMonth] = useState(() => fromIso(from))
  const [a, setA] = useState<string | undefined>(from)
  const [b, setB] = useState<string | undefined>(to)
  const [hover, setHover] = useState<string | null>(null)
  const close = useCallback(() => setOpen(false), [])
  const start = () => { setA(from); setB(to); setMonth(fromIso(from)); setOpen(true) }
  const pick = (s: string) => {
    if (!a || b) { setA(s); setB(undefined) }
    else if (s < a) { setB(a); setA(s) }
    else setB(s)
  }
  const apply = () => { if (a) onChange({ from: a, to: b ?? a }); setOpen(false) }
  const sameYear = from.slice(0, 4) === to.slice(0, 4)
  const label = from === to ? fmtDate(from, false) : `${fromIso(from).toLocaleDateString('tr-TR', sameYear ? { day: 'numeric', month: 'short' } : { day: 'numeric', month: 'short', year: 'numeric' })} – ${fmtDate(to, false)}`
  const days = a ? Math.round((fromIso(b ?? a).getTime() - fromIso(a).getTime()) / 864e5) + 1 : 0

  return (
    <>
      <button ref={trigger} type="button" onClick={() => (open ? close() : start())} aria-haspopup="dialog" aria-expanded={open} aria-label="Tarih aralığı"
        className={triggerCls('sm', open, false, false, true)}>
        <CalendarDays className="size-4 shrink-0 text-olive-800" />
        <span className="tabular whitespace-nowrap">{label}</span>
        <ChevronDown className={cx('size-4 shrink-0 text-stone-500 transition-transform', open && 'rotate-180')} />
      </button>
      <Popover anchor={trigger} open={open} onClose={close} title="Tarih aralığı" className="px-1 sm:p-3"
        footer={
          <div className="grid gap-2.5">
            <div className="text-center text-[13px] font-semibold text-stone-500 sm:text-left">
              {!a ? 'Başlangıç gününü seçin' : !b ? `${fmtDate(a, false)} – bitiş gününü seçin` : `${fmtDate(a, false)} – ${fmtDate(b, false)} · ${days} gün`}
            </div>
            <div className="flex gap-2 sm:justify-end">
              <button type="button" onClick={close} className="h-11 flex-1 rounded-full border border-stone-300 px-4 text-sm font-semibold sm:h-9 sm:flex-none">Vazgeç</button>
              <button type="button" onClick={apply} disabled={!a} className="h-11 flex-1 rounded-full bg-olive-800 px-5 text-sm font-semibold text-cream disabled:opacity-50 sm:h-9 sm:flex-none">Uygula</button>
            </div>
          </div>
        }>
        <Calendar month={month} setMonth={setMonth} from={a} to={b} hover={hover} setHover={setHover} onPick={pick} max={max} />
      </Popover>
    </>
  )
}

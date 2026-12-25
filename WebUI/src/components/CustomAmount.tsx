import { useContext } from 'react'
import { numStr, tl } from '../lib/format'
import { cx, DirtyContext, Field, NumInput } from './ui'

/** Tutar birim fiyat/tarife yerine elle girildiyse altında kısa bilgi verir. */
export const CustomNote = ({ normal, className }: { normal?: number | null; className?: string }) =>
  normal == null ? null : <span className={cx('block whitespace-nowrap text-xs font-medium text-amber-700', className)}>Özel tutar · normali {tl(normal)}</span>

const CHIPS = [['Yarısı', 0.5], ['1,5 katı', 1.5], ['2 katı', 2]] as const

export function CustomAmountField({ label, value, normal, hint, onChange }: { label: string; value: string; normal: number | null; hint: string; onChange: (v: string) => void }) {
  const markDirty = useContext(DirtyContext)
  return (
    <div className="space-y-2">
      <Field label={label} hint={hint}><NumInput value={value} onChange={(e) => onChange(e.target.value)} placeholder={normal ? numStr(normal) : 'Toplam tutar'} className="text-lg" /></Field>
      {!!normal && (
        <div className="flex flex-wrap gap-1.5">
          {CHIPS.map(([name, k]) => (
            <button key={name} type="button" onClick={() => { markDirty?.(); onChange(numStr(Math.round(normal * k * 100) / 100)) }}
              className="h-8 rounded-full bg-cream-deep px-3 text-xs font-semibold text-stone-700 transition hover:bg-stone-200">{name}</button>
          ))}
        </div>
      )}
    </div>
  )
}

import { useId } from 'react'
import { cx } from './ui'

/** Ekskava logosu: altın daire içinde ekskavatör. Koyu ve açık zeminde kullanılabilir. */
export function Logo({ size = 36, onDark = false, showName = true, className }: { size?: number; onDark?: boolean; showName?: boolean; className?: string }) {
  const id = useId()
  return (
    <span className={cx('inline-flex items-center gap-2.5', className)}>
      <svg width={size} height={size} viewBox="0 0 48 48" role="img" aria-label="Ekskava" className="block flex-none">
        <defs>
          <linearGradient id={`${id}g`} x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stopColor="#e6d08e" />
            <stop offset="0.45" stopColor="#c9a84c" />
            <stop offset="1" stopColor="#a88932" />
          </linearGradient>
        </defs>
        <circle cx="24" cy="24" r="22" fill={`url(#${id}g)`} />
        <circle cx="24" cy="24" r="18.5" fill="none" stroke="#1a1a18" strokeOpacity="0.22" strokeWidth="1.2" />
        {/* Ekskavatör: gövde, palet, bom ve kova */}
        <g fill="#1e2814">
          <path d="M10.5 31.5h15l1.6-5.2h-5l-3.2-6.6-4.6 2.3 2.6 4.3H12.4z" />
          <rect x="9.5" y="32.6" width="17.5" height="4.6" rx="2.3" />
          <path d="M26.4 26.3l7.3-11.1 3.1 2-6.6 10.2z" />
          <path d="M33.7 15.2l5 1.4-1.4 5.1-3.3-2.2z" />
        </g>
        <g fill="#e6d08e">
          <circle cx="13" cy="34.9" r="1.1" />
          <circle cx="18.2" cy="34.9" r="1.1" />
          <circle cx="23.4" cy="34.9" r="1.1" />
        </g>
      </svg>
      {showName && (
        <span className={cx('font-display text-[19px] font-extrabold tracking-tight', onDark ? 'text-cream' : 'text-stone-900')}>
          Eks<span className={onDark ? 'text-brand-200' : 'text-brand-600'}>kava</span>
        </span>
      )}
    </span>
  )
}

import { useEffect, useState } from 'react'
import { AlertTriangle, CheckCircle2, Info, XCircle } from 'lucide-react'

type Kind = 'success' | 'error' | 'info' | 'alert'
interface Toast { id: number; kind: Kind; title: string; text?: string }

let listeners: ((t: Toast[]) => void)[] = []
let items: Toast[] = []
let seq = 1

function push(kind: Kind, title: string, text?: string) {
  const t = { id: seq++, kind, title, text }
  items = [...items, t].slice(-4)
  listeners.forEach((l) => l(items))
  setTimeout(() => {
    items = items.filter((x) => x.id !== t.id)
    listeners.forEach((l) => l(items))
  }, kind === 'error' || kind === 'alert' ? 6000 : 3000)
}

export const toast = {
  success: (title: string) => push('success', title),
  error: (title: string) => push('error', title),
  info: (title: string, text?: string) => push('info', title, text),
  alert: (title: string, text?: string) => push('alert', title, text),
}

const styles: Record<Kind, string> = {
  success: 'bg-olive-800 text-cream ring-1 ring-brand-400/30',
  error: 'bg-red-600 text-white',
  info: 'bg-stone-800 text-cream',
  alert: 'bg-gold text-stone-900',
}
const icons = { success: CheckCircle2, error: XCircle, info: Info, alert: AlertTriangle }

export function Toaster() {
  const [list, setList] = useState<Toast[]>([])
  useEffect(() => {
    listeners.push(setList)
    return () => { listeners = listeners.filter((l) => l !== setList) }
  }, [])
  return (
    <div className="pointer-events-none fixed inset-x-0 top-2 z-[100] flex flex-col items-center gap-2 px-3">
      {list.map((t) => {
        const Icon = icons[t.kind]
        return (
          <div key={t.id} className={`pointer-events-auto flex w-full max-w-md items-start gap-2 rounded-[14px] px-4 py-3 shadow-lg ${styles[t.kind]}`}>
            <Icon className="mt-0.5 size-5 shrink-0" />
            <div className="min-w-0">
              <div className="font-semibold">{t.title}</div>
              {t.text && <div className="text-sm opacity-90">{t.text}</div>}
            </div>
          </div>
        )
      })}
    </div>
  )
}

import { useQuery } from '@tanstack/react-query'
import { History } from 'lucide-react'
import { api } from '../lib/api'
import { dateTimeTr } from '../lib/format'
import type { RecordRevision, RecordType } from '../lib/types'
import { Spinner } from './ui'

/** Bir kaydın düzeltme geçmişi: kim, ne zaman, hangi alanı neden değiştirdi. */
export function RevisionHistory({ type, id }: { type: RecordType; id: string }) {
  const { data, isLoading } = useQuery({
    queryKey: ['revisions', type, id],
    queryFn: () => api.get<RecordRevision[]>(`/records/${type}/${id}/revisions`),
  })
  if (isLoading) return <Spinner className="py-4" />
  if (!data?.length) return null
  return (
    <div className="mt-4">
      <div className="mb-2 flex items-center gap-1 text-sm font-semibold text-stone-700"><History className="size-4" /> Değişiklik geçmişi</div>
      <ol className="space-y-2">
        {data.map((r) => (
          <li key={r.id} className="rounded-xl bg-white p-3 text-sm ring-1 ring-stone-200">
            <div className="flex flex-wrap justify-between gap-2 text-xs text-stone-500">
              <span>{r.changedByName ?? 'Sistem'}</span><span>{dateTimeTr(r.changedAt)}</span>
            </div>
            <div className="mt-1 font-medium">“{r.reason}”</div>
            <ul className="mt-1 space-y-0.5">
              {r.changes.map((c, i) => (
                <li key={i} className="text-stone-600">
                  {c.field}: <span className="text-red-600 line-through">{c.oldValue || '—'}</span> → <span className="font-medium text-emerald-700">{c.newValue || '—'}</span>
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ol>
    </div>
  )
}

export function DetailRow({ label, value }: { label: string; value: React.ReactNode }) {
  return (
    <div className="flex justify-between gap-4 border-b border-stone-100 py-2 text-sm last:border-0">
      <span className="text-stone-500">{label}</span>
      <span className="tabular text-right font-medium">{value}</span>
    </div>
  )
}

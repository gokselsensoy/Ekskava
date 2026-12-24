import { useMemo, useState } from 'react'
import { api } from '../lib/api'
import { useAuth } from '../lib/auth'
import { useAction, useLookups } from '../lib/hooks'
import { L, num, numStr, options, parseNum, todayIso, tl, unitPrice } from '../lib/format'
import type { BillingUnit, Expense, FuelEntry, WorkLog } from '../lib/types'
import { Button, Field, FormSection, Input, NumInput, Select, Sheet, Textarea, Toggle } from './ui'
import { QuickSiteSheet, SiteField } from './SiteField'
import { toast } from './toast'

/**
 * mode:
 *  - create: operatör kendi adına, yönetici operatör seçerek girer
 *  - edit:   operatör onaylanmamış kaydını düzenler
 *  - correct: yönetici düzeltir (gerekçe zorunlu, değişiklik geçmişe yazılır)
 */
export type FormMode = 'create' | 'edit' | 'correct'

const INVALIDATE = ['worklogs', 'fuel', 'expenses', 'dashboard', 'driver-dashboard', 'alerts', 'revisions', 'reports', 'settlements', 'open-worklogs']

function ManagerBlock({ mode, reason, setReason, approve, setApprove }: { mode: FormMode; reason: string; setReason: (v: string) => void; approve: boolean; setApprove: (v: boolean) => void }) {
  if (mode !== 'correct') return null
  return (
    <div className="space-y-3 rounded-[14px] border border-amber-200 bg-amber-50 p-4">
      <div className="eyebrow text-amber-700">Düzeltme</div>
      <Field label="Düzeltme gerekçesi *" hint="Operatöre bildirim olarak gider ve değişiklik geçmişinde saklanır.">
        <Input value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Örn: 10 saat yazılmış, 2 saat olacak" />
      </Field>
      <Toggle checked={approve} onChange={setApprove} label="Kaydet ve onayla" />
    </div>
  )
}

function DriverSelect({ value, onChange, required }: { value: string; onChange: (v: string) => void; required?: boolean }) {
  const { data } = useLookups()
  return (
    <Field label={required ? 'Operatör *' : 'Operatör'}>
      <Select value={value} onChange={(e) => onChange(e.target.value)} placeholder={required ? 'Seçin' : '— Şirket adına —'}
        options={(data?.drivers ?? []).map((d) => ({ value: d.id, label: d.name }))} />
    </Field>
  )
}

/* ====================== PUANTAJ ====================== */
const EXTERNAL = '__external'
export function WorkLogForm({ open, onClose, mode, record }: { open: boolean; onClose: () => void; mode: FormMode; record?: WorkLog }) {
  const { isManager, user } = useAuth()
  const { data: lk } = useLookups()
  const [useTimes, setUseTimes] = useState(!!record?.startTime)
  const [addingSite, setAddingSite] = useState(false)
  const [siteAdded, setSiteAdded] = useState(false)
  const [f, setF] = useState(() => ({
    driverId: record?.driverId ?? '',
    machineId: record?.externalMachine ? EXTERNAL : record?.machineId ?? '',
    externalMachine: record?.externalMachine ?? '',
    siteId: record?.siteId ?? '',
    workDate: record?.workDate ?? todayIso(),
    startTime: record?.startTime?.slice(0, 5) ?? '08:00',
    endTime: record?.endTime?.slice(0, 5) ?? '18:00',
    breakMinutes: String(record?.breakMinutes ?? 60),
    workedHours: numStr(record?.workedHours),
    meterStart: numStr(record?.meterStart),
    meterEnd: numStr(record?.meterEnd),
    tripCount: record?.tripCount?.toString() ?? '',
    volumeM3: numStr(record?.volumeM3),
    weightKg: numStr(record?.weightKg),
    notes: record?.notes ?? '',
    // yönetici düzeltmesi
    reason: '', approve: true,
    overridePay: false, payType: record?.payType && record.payType !== 'Undefined' ? record.payType : 'Hourly',
    payRate: numStr(record?.payRate), recalc: false,
    billingUnit: (record?.billingUnit ?? 'Hour') as string, billingHourlyRate: numStr(record?.billingHourlyRate), dieselPrice: numStr(record?.dieselPrice),
  }))
  const set = (k: keyof typeof f) => (v: string | boolean) => setF((s) => ({ ...s, [k]: v }))

  // Dışarıdan çalışan operatör kendi makinesiyle gelebilir: listede "dış makine" seçeneği çıkar.
  const workerId = isManager ? f.driverId : user?.driverId
  const worker = lk?.drivers.find((d) => d.id === workerId)
  const canExternal = worker?.employmentType === 'Subcontractor'
  const isExternal = f.machineId === EXTERNAL
  const machineOptions = [
    ...(canExternal || isExternal ? [{ value: EXTERNAL, label: 'Kendi makinesi (dış makine)' }] : []),
    ...(lk?.machines ?? []).map((m) => ({ value: m.id, label: m.plateNumber ? `${m.name} (${m.plateNumber})` : m.name })),
  ]
  const pickDriver = (id: string) => {
    const d = lk?.drivers.find((x) => x.id === id)
    setF((s) => ({ ...s, driverId: id, machineId: s.machineId === EXTERNAL && d?.employmentType !== 'Subcontractor' ? '' : s.machineId }))
  }

  const machine = lk?.machines.find((m) => m.id === f.machineId)
  const site = lk?.sites.find((s) => s.id === f.siteId)
  // Kamyon saatle değil sefer, m³ veya kg ile hesaplanır; form ona göre değişir.
  const unit = (mode === 'correct' ? f.billingUnit : machine && machine.id === record?.machineId ? record.billingUnit : machine?.billingUnit ?? 'Hour') as BillingUnit
  const byHour = unit === 'Hour'
  const hoursRequired = byHour || !!worker?.paidHourly
  const meterUnit = machine ? L.meterUnit[machine.meterType] : 'sa'

  const meterDiff = useMemo(() => {
    const a = parseNum(f.meterStart), b = parseNum(f.meterEnd)
    return a !== null && b !== null ? b - a : null
  }, [f.meterStart, f.meterEnd])
  const timeHours = useMemo(() => {
    if (!useTimes) return null
    const [sh, sm] = f.startTime.split(':').map(Number), [eh, em] = f.endTime.split(':').map(Number)
    let mins = eh * 60 + em - (sh * 60 + sm)
    if (mins < 0) mins += 24 * 60
    return Math.max(0, (mins - (parseNum(f.breakMinutes) ?? 0)) / 60)
  }, [useTimes, f.startTime, f.endTime, f.breakMinutes])

  /** Makine/şantiye değişince geçerli olacak fatura birimi ve fiyatı (sunucudaki kuralla aynı). */
  const termsFor = (machineId: string, siteId: string) => {
    const m = lk?.machines.find((x) => x.id === machineId), trip = lk?.sites.find((x) => x.id === siteId)?.pricePerTrip
    if (!m) return trip ? { billingUnit: 'Trip', billingHourlyRate: numStr(trip) } : { billingUnit: 'Hour', billingHourlyRate: '' }
    return { billingUnit: m.billingUnit as string, billingHourlyRate: numStr(m.billingUnit === 'Trip' ? trip ?? m.unitPrice : m.unitPrice) }
  }
  const pickSite = (id: string) => setF((s) => ({ ...s, siteId: id, ...(mode === 'correct' ? termsFor(s.machineId, id) : {}) }))
  const pickMachine = (id: string) => {
    const m = lk?.machines.find((x) => x.id === id)
    if (m && m.billingUnit !== 'Hour') setUseTimes(false)
    setF((s) => ({ ...s, machineId: id, ...(mode === 'correct' ? termsFor(id, s.siteId) : {}), meterStart: s.meterStart || (m && mode === 'create' ? numStr(m.currentMeterReading) : s.meterStart) }))
  }

  const typedHours = useTimes ? timeHours : parseNum(f.workedHours) ?? (byHour && machine?.meterType === 'HourMeter' && meterDiff ? meterDiff : null)
  const quantity = { Hour: typedHours, Trip: parseNum(f.tripCount), CubicMeter: parseNum(f.volumeM3), Kilogram: parseNum(f.weightKg) }[unit]
  const price = mode === 'correct' ? parseNum(f.billingHourlyRate)
    : machine && machine.id === record?.machineId && f.siteId === (record.siteId ?? '') ? record.billingHourlyRate : parseNum(termsFor(f.machineId, f.siteId).billingHourlyRate)

  const save = useAction(async () => {
    const body: Record<string, unknown> = {
      machineId: isExternal ? null : f.machineId || null,
      externalMachine: isExternal ? f.externalMachine.trim() : null,
      siteId: f.siteId || null,
      workDate: f.workDate,
      startTime: useTimes ? f.startTime : null,
      endTime: useTimes ? f.endTime : null,
      breakMinutes: useTimes ? parseNum(f.breakMinutes) ?? 0 : 0,
      workedHours: useTimes ? null : typedHours,
      meterStart: parseNum(f.meterStart),
      meterEnd: parseNum(f.meterEnd),
      tripCount: parseNum(f.tripCount),
      volumeM3: parseNum(f.volumeM3),
      weightKg: parseNum(f.weightKg),
      notes: f.notes || null,
    }
    if (mode === 'create') {
      if (isManager) body.driverId = f.driverId || null
      return api.post('/worklogs', body)
    }
    if (mode === 'edit') return api.put(`/worklogs/${record!.id}`, body)
    Object.assign(body, {
      driverId: f.driverId, reason: f.reason, approve: f.approve,
      overridePay: f.overridePay, payType: f.overridePay ? f.payType : null, payRate: f.overridePay ? parseNum(f.payRate) : null,
      recalculatePayFromRates: !f.overridePay && f.recalc,
      billingUnit: f.billingUnit, billingHourlyRate: parseNum(f.billingHourlyRate), clearBillingRate: parseNum(f.billingHourlyRate) === null,
      dieselPrice: parseNum(f.dieselPrice) !== (record?.dieselPrice ?? null) ? parseNum(f.dieselPrice) : null,
    })
    return api.put(`/worklogs/${record!.id}/correct`, body)
  }, { success: mode === 'correct' ? 'Puantaj düzeltildi' : 'Puantaj kaydedildi', invalidate: INVALIDATE, onSuccess: onClose })

  const submit = () => {
    if (isManager && mode === 'create' && !f.driverId) return toast.error('Operatör seçin')
    if (isExternal && !f.externalMachine.trim()) return toast.error('Dış makinenin adını / plakasını yazın')
    if (!byHour && !quantity) return toast.error({ Trip: 'Sefer sayısını girin', CubicMeter: 'Taşınan metreküpü girin', Kilogram: 'Taşınan yükü kilogram olarak girin' }[unit as 'Trip'])
    if (hoursRequired && !typedHours) return toast.error(byHour ? 'Çalışılan saati girin' : 'Bu operatör saatlik ücret alıyor, çalıştığı saati de girin')
    if (mode === 'correct' && f.reason.trim().length < 3) return toast.error('Düzeltme gerekçesi yazın')
    save.mutate(undefined)
  }

  const title = mode === 'create' ? 'Puantaj gir' : mode === 'edit' ? 'Puantajı düzenle' : 'Puantajı düzelt'
  return (
    <>
    <Sheet open={open} onClose={onClose} title={title} dirty={siteAdded}
      description={mode === 'create' ? `Hangi makinede, nerede ve ne kadar çalışıldığını girin. ${isManager ? 'Sizin girdiğiniz kayıt doğrudan onaylı kaydedilir.' : 'Kayıt patron onayına gider.'}` : mode === 'edit' ? 'Kayıt onaylanana kadar düzenleyebilirsiniz.' : 'Değişiklikler gerekçesiyle birlikte kayıt geçmişine yazılır ve operatöre bildirilir.'}
      footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>{mode === 'correct' ? 'Düzeltmeyi kaydet' : 'Kaydet'}</Button>}>
      <div className="space-y-4">
        {isManager && (mode === 'create' || mode === 'correct') && <DriverSelect value={f.driverId} onChange={pickDriver} required />}
        {mode === 'correct' && record && record.reportedWorkedHours !== record.workedHours && (
          <div className="text-sm text-stone-600">Operatörün ilk bildirdiği: <b>{num(record.reportedWorkedHours)} saat</b></div>
        )}
        <FormSection title="Ne zaman, nerede?">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Tarih *" className="col-span-2 sm:col-span-1"><Input type="date" value={f.workDate} max={todayIso()} onChange={(e) => set('workDate')(e.target.value)} /></Field>
          <Field label="Makine" className="col-span-2 sm:col-span-1">
            <Select value={f.machineId} onChange={(e) => pickMachine(e.target.value)} placeholder="Seçin" options={machineOptions} />
          </Field>
          {isExternal && (
            <Field label="Dış makine *" className="col-span-2" hint="Operatörün kendi getirdiği makine. Şirket makinelerinin raporlarına dahil edilmez.">
              <Input value={f.externalMachine} onChange={(e) => set('externalMachine')(e.target.value)} placeholder="Örn: JCB 3CX · 34 XY 99" maxLength={150} />
            </Field>
          )}
          <SiteField className="col-span-2" value={f.siteId} onChange={pickSite} onAdd={() => setAddingSite(true)} />
        </div>
        </FormSection>

        {!byHour && (
          <FormSection title="Ne kadar taşındı?" hint={`Bu iş ${L.billingUnit[unit].toLocaleLowerCase('tr')} üzerinden hesaplanır.`}>
            {unit === 'Trip' && <Field label="Sefer sayısı *"><NumInput inputMode="numeric" value={f.tripCount} onChange={(e) => set('tripCount')(e.target.value)} placeholder="Örn: 12" className="text-lg" /></Field>}
            {unit === 'CubicMeter' && <Field label="Taşınan metreküp (m³) *"><NumInput value={f.volumeM3} onChange={(e) => set('volumeM3')(e.target.value)} placeholder="Örn: 64" className="text-lg" /></Field>}
            {unit === 'Kilogram' && <Field label="Taşınan yük (kg) *" hint={parseNum(f.weightKg) ? `${num(parseNum(f.weightKg)! / 1000)} ton` : 'Kantar fişindeki toplam kilogram'}><NumInput value={f.weightKg} onChange={(e) => set('weightKg')(e.target.value)} placeholder="Örn: 25400" className="text-lg" /></Field>}
          </FormSection>
        )}
        <FormSection title={byHour ? 'Ne kadar çalışıldı?' : hoursRequired ? 'Kaç saat çalışıldı?' : 'Çalışma saati (isteğe bağlı)'}
          hint={byHour ? 'Toplam saati yazın ya da başlangıç–bitiş saatini girin.' : hoursRequired ? 'Operatör saatlik ücret aldığı için gerekli.' : 'Müşteri tutarını etkilemez; bilmiyorsanız boş bırakın.'}>
          <div className="mb-3 flex rounded-full bg-cream-deep p-1 text-sm">
            <button type="button" className={`h-9 flex-1 rounded-full transition ${!useTimes ? 'bg-olive-800 font-semibold text-cream' : 'text-stone-600'}`} onClick={() => setUseTimes(false)}>Toplam saat</button>
            <button type="button" className={`h-9 flex-1 rounded-full transition ${useTimes ? 'bg-olive-800 font-semibold text-cream' : 'text-stone-600'}`} onClick={() => setUseTimes(true)}>Başlangıç – bitiş</button>
          </div>
          {useTimes ? (
            <div className="grid grid-cols-3 gap-2">
              <Field label="Başlangıç"><Input type="time" value={f.startTime} onChange={(e) => set('startTime')(e.target.value)} /></Field>
              <Field label="Bitiş"><Input type="time" value={f.endTime} onChange={(e) => set('endTime')(e.target.value)} /></Field>
              <Field label="Mola (dk)"><NumInput value={f.breakMinutes} onChange={(e) => set('breakMinutes')(e.target.value)} /></Field>
              <div className="col-span-3 rounded-[10px] bg-cream px-3 py-2 text-sm text-stone-600">Hesaplanan: <b className="text-stone-900">{num(timeHours)} saat</b></div>
            </div>
          ) : (
            <Field label={hoursRequired ? 'Çalışılan saat *' : 'Çalışılan saat'} hint={meterDiff !== null ? `Saatmetre farkı: ${num(meterDiff)} ${meterUnit}` : undefined}>
              <NumInput value={f.workedHours} onChange={(e) => set('workedHours')(e.target.value)} placeholder="Örn: 8 veya 8,5" className="text-lg" />
            </Field>
          )}
        </FormSection>

        <FormSection title={byHour ? 'Sayaç ve iş miktarı' : 'Ek bilgiler'} hint={byHour ? 'Saatmetre değerleri girilen saati doğrulamak için kullanılır.' : 'İsteğe bağlı'}>
        <div className="grid grid-cols-2 gap-3">
          <Field label={`Sayaç başı (${meterUnit})`}><NumInput value={f.meterStart} onChange={(e) => set('meterStart')(e.target.value)} /></Field>
          <Field label={`Sayaç sonu (${meterUnit})`}><NumInput value={f.meterEnd} onChange={(e) => set('meterEnd')(e.target.value)} /></Field>
          {unit !== 'Trip' && <Field label={byHour ? 'Sefer / kamyon sayısı' : 'Sefer sayısı'} hint={byHour ? 'Kaç kamyon yüklendi' : undefined}>
            <NumInput inputMode="numeric" value={f.tripCount} onChange={(e) => set('tripCount')(e.target.value)} />
          </Field>}
          {unit !== 'CubicMeter' && <Field label="Hacim (m³)"><NumInput value={f.volumeM3} onChange={(e) => set('volumeM3')(e.target.value)} /></Field>}
          {!byHour && unit !== 'Kilogram' && <Field label="Yük (kg)"><NumInput value={f.weightKg} onChange={(e) => set('weightKg')(e.target.value)} /></Field>}
        </div>
        </FormSection>
        {isManager && (
          <div className="flex flex-wrap items-baseline justify-between gap-2 rounded-[14px] bg-olive-800 px-4 py-3 text-cream">
            <span className="text-sm">Müşteri tutarı{site?.customerName ? ` · ${site.customerName}` : ''}</span>
            <span className="tabular text-right">
              {price ? <><span className="text-sm text-cream/70">{num(quantity ?? 0)} {L.billingShort[unit]} × {unitPrice(price)} = </span><b className="text-lg">{tl(Math.round((quantity ?? 0) * price * 100) / 100)}</b></> : <span className="text-sm text-cream/80">Fiyat tanımlı değil</span>}
            </span>
          </div>
        )}
        <Field label="Not"><Textarea value={f.notes} onChange={(e) => set('notes')(e.target.value)} placeholder="Arıza, bekleme, iş tanımı..." /></Field>

        {mode === 'correct' && (
          <FormSection title="Ücret ve fatura">
          <div className="space-y-3">
            <div className="text-sm text-stone-600">
              Kayıttaki ücret: <b>{L.payType[record?.payType ?? 'Undefined']} {tl(record?.payRate)}</b> — kayıt anındaki tarife saklanır, tarife değişse de eski kayıt değişmez.
            </div>
            <Toggle checked={f.recalc} onChange={set('recalc')} label="Ücreti güncel tarifeden yeniden hesapla" hint="Kayıt tarihindeki tarife tanımına göre" />
            <Toggle checked={f.overridePay} onChange={set('overridePay')} label="Bu kayıt için ücreti elle belirle" />
            {f.overridePay && (
              <div className="grid grid-cols-2 gap-2">
                <Select value={f.payType} onChange={(e) => set('payType')(e.target.value)} options={options({ Hourly: 'Saatlik', Daily: 'Günlük', Monthly: 'Aylık' })} />
                <NumInput value={f.payRate} onChange={(e) => set('payRate')(e.target.value)} placeholder="Tutar (TL)" />
              </div>
            )}
            <div className="grid grid-cols-2 gap-2">
              <Field label="Müşteri hesap birimi"><Select value={f.billingUnit} onChange={(e) => setF((s) => ({ ...s, billingUnit: e.target.value, billingHourlyRate: '' }))} options={options(L.billingUnit)} /></Field>
              <Field label={`Müşteri fiyatı (TL/${L.billingShort[unit]})`} hint="Boşsa faturalanmaz"><NumInput value={f.billingHourlyRate} onChange={(e) => set('billingHourlyRate')(e.target.value)} /></Field>
            </div>
            <Field label="O günkü mazot fiyatı (TL/lt)" hint="Otomatik alınır; gelmediyse ya da farklıysa elle yazın.">
              <NumInput value={f.dieselPrice} onChange={(e) => set('dieselPrice')(e.target.value)} />
            </Field>
          </div>
          </FormSection>
        )}
        <ManagerBlock mode={mode} reason={f.reason} setReason={set('reason')} approve={f.approve} setApprove={set('approve')} />
        {mode === 'create' && !isManager && user && <p className="text-xs text-stone-500">Kayıt patron onayına gider. Onaylanana kadar düzenleyebilirsiniz.</p>}
      </div>
    </Sheet>
    {addingSite && <QuickSiteSheet onClose={() => setAddingSite(false)} onCreated={(id) => { pickSite(id); setSiteAdded(true) }} />}
    </>
  )
}

/* ====================== YAKIT ====================== */
export function FuelForm({ open, onClose, mode, record }: { open: boolean; onClose: () => void; mode: FormMode; record?: FuelEntry }) {
  const { isManager } = useAuth()
  const { data: lk } = useLookups()
  const [f, setF] = useState(() => ({
    driverId: record?.driverId ?? '',
    machineId: record?.machineId ?? '',
    siteId: record?.siteId ?? '',
    date: record?.date ?? todayIso(),
    fuelType: record?.fuelType ?? 'Diesel',
    liters: numStr(record?.liters),
    unitPrice: numStr(record?.unitPrice),
    totalAmount: numStr(record?.totalAmount),
    meterReading: numStr(record?.meterReading),
    station: record?.station ?? '',
    paymentMethod: record?.paymentMethod ?? 'CompanyCard',
    receiptNumber: record?.receiptNumber ?? '',
    notes: record?.notes ?? '',
    reason: '', approve: true,
  }))
  const set = (k: keyof typeof f) => (v: string | boolean) => setF((s) => ({ ...s, [k]: v }))
  const liters = parseNum(f.liters), price = parseNum(f.unitPrice), total = parseNum(f.totalAmount)
  const calc = liters && price ? liters * price : liters && total ? total / liters : null

  const save = useAction(async () => {
    const body: Record<string, unknown> = {
      machineId: f.machineId, siteId: f.siteId || null, date: f.date, fuelType: f.fuelType,
      liters, unitPrice: price, totalAmount: price ? null : total,
      meterReading: parseNum(f.meterReading), station: f.station || null, paymentMethod: f.paymentMethod,
      receiptNumber: f.receiptNumber || null, notes: f.notes || null,
    }
    if (mode === 'create') { if (isManager) body.driverId = f.driverId || null; return api.post('/fuelentries', body) }
    if (mode === 'edit') return api.put(`/fuelentries/${record!.id}`, body)
    Object.assign(body, { driverId: f.driverId || null, reason: f.reason, approve: f.approve })
    return api.put(`/fuelentries/${record!.id}/correct`, body)
  }, { success: 'Yakıt kaydedildi', invalidate: INVALIDATE, onSuccess: onClose })

  const submit = () => {
    if (!f.machineId) return toast.error('Makine seçin')
    if (!liters) return toast.error('Litre girin')
    if (!price && !total) return toast.error('Litre fiyatı veya toplam tutarı girin')
    if (mode === 'correct' && f.reason.trim().length < 3) return toast.error('Düzeltme gerekçesi yazın')
    save.mutate(undefined)
  }

  return (
    <Sheet open={open} onClose={onClose} title={mode === 'create' ? 'Yakıt gir' : mode === 'edit' ? 'Yakıtı düzenle' : 'Yakıtı düzelt'}
      description={mode === 'correct' ? 'Değişiklikler gerekçesiyle birlikte kayıt geçmişine yazılır.' : `Litreyi ve litre fiyatını (ya da fişteki toplamı) girin; diğeri otomatik hesaplanır.${isManager ? ' Sizin girdiğiniz kayıt doğrudan onaylanır.' : ''}`}
      footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>}>
      <div className="space-y-4">
        {isManager && mode !== 'edit' && <DriverSelect value={f.driverId} onChange={set('driverId')} />}
        {mode === 'correct' && record && (record.reportedLiters !== record.liters || record.reportedTotalAmount !== record.totalAmount) && (
          <div className="text-sm text-stone-600">Operatörün ilk bildirdiği: <b>{num(record.reportedLiters)} lt / {tl(record.reportedTotalAmount)}</b></div>
        )}
        <FormSection title="Hangi makineye?">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Tarih *"><Input type="date" value={f.date} max={todayIso()} onChange={(e) => set('date')(e.target.value)} /></Field>
          <Field label="Yakıt türü"><Select value={f.fuelType} onChange={(e) => set('fuelType')(e.target.value)} options={options(L.fuelType)} /></Field>
          <Field label="Makine *" className="col-span-2">
            <Select value={f.machineId} onChange={(e) => set('machineId')(e.target.value)} placeholder="Seçin"
              options={(lk?.machines ?? []).map((m) => ({ value: m.id, label: m.plateNumber ? `${m.name} (${m.plateNumber})` : m.name }))} />
          </Field>
        </div>
        </FormSection>
        <FormSection title="Miktar ve tutar">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Litre *"><NumInput value={f.liters} onChange={(e) => set('liters')(e.target.value)} className="text-lg" /></Field>
          <Field label="Litre fiyatı (TL)"><NumInput value={f.unitPrice} onChange={(e) => set('unitPrice')(e.target.value)} className="text-lg" /></Field>
          {!price && <Field label="veya Toplam tutar (TL)" className="col-span-2"><NumInput value={f.totalAmount} onChange={(e) => set('totalAmount')(e.target.value)} /></Field>}
          {calc !== null && <div className="col-span-2 rounded-[10px] bg-cream px-3 py-2 text-sm">{price ? <>Toplam: <b>{tl(calc)}</b></> : <>Litre fiyatı: <b>{tl(calc)}</b></>}</div>}
          <Field label="Ödeme"><Select value={f.paymentMethod} onChange={(e) => set('paymentMethod')(e.target.value)} options={options(L.paymentMethod)} /></Field>
          <Field label="Fiş no"><Input value={f.receiptNumber} onChange={(e) => set('receiptNumber')(e.target.value)} /></Field>
        </div>
        {f.paymentMethod === 'PaidByDriver' && <p className="mt-3 rounded-[10px] bg-brand-50 p-3 text-sm text-brand-700">Kendi cebinizden ödediğiniz tutar hesabınıza alacak olarak yazılır.</p>}
        </FormSection>
        <FormSection title="Ek bilgiler" hint="İsteğe bağlı">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Sayaç (sa/km)"><NumInput value={f.meterReading} onChange={(e) => set('meterReading')(e.target.value)} /></Field>
          <Field label="İstasyon"><Input value={f.station} onChange={(e) => set('station')(e.target.value)} /></Field>
          <Field label="Şantiye" className="col-span-2">
            <Select value={f.siteId} onChange={(e) => set('siteId')(e.target.value)} placeholder="—" options={(lk?.sites ?? []).map((s) => ({ value: s.id, label: s.name }))} />
          </Field>
          <Field label="Not" className="col-span-2"><Textarea value={f.notes} onChange={(e) => set('notes')(e.target.value)} /></Field>
        </div>
        </FormSection>
        <ManagerBlock mode={mode} reason={f.reason} setReason={set('reason')} approve={f.approve} setApprove={set('approve')} />
      </div>
    </Sheet>
  )
}

/* ====================== MASRAF ====================== */
export function ExpenseForm({ open, onClose, mode, record }: { open: boolean; onClose: () => void; mode: FormMode; record?: Expense }) {
  const { isManager } = useAuth()
  const { data: lk } = useLookups()
  const [f, setF] = useState(() => ({
    driverId: record?.driverId ?? '',
    date: record?.date ?? todayIso(),
    category: record?.category ?? 'Repair',
    amount: numStr(record?.amount),
    machineId: record?.machineId ?? '',
    siteId: record?.siteId ?? '',
    paymentMethod: record?.paymentMethod ?? (isManager ? 'Cash' : 'PaidByDriver'),
    description: record?.description ?? '',
    reason: '', approve: true,
  }))
  const set = (k: keyof typeof f) => (v: string | boolean) => setF((s) => ({ ...s, [k]: v }))

  const save = useAction(async () => {
    const body: Record<string, unknown> = {
      date: f.date, category: f.category, amount: parseNum(f.amount), machineId: f.machineId || null,
      siteId: f.siteId || null, paymentMethod: f.paymentMethod, description: f.description || null,
    }
    if (mode === 'create') { if (isManager) body.driverId = f.driverId || null; return api.post('/expenses', body) }
    if (mode === 'edit') return api.put(`/expenses/${record!.id}`, body)
    Object.assign(body, { driverId: f.driverId || null, reason: f.reason, approve: f.approve })
    return api.put(`/expenses/${record!.id}/correct`, body)
  }, { success: 'Masraf kaydedildi', invalidate: INVALIDATE, onSuccess: onClose })

  const submit = () => {
    if (!parseNum(f.amount)) return toast.error('Tutar girin')
    if (mode === 'correct' && f.reason.trim().length < 3) return toast.error('Düzeltme gerekçesi yazın')
    save.mutate(undefined)
  }

  return (
    <Sheet open={open} onClose={onClose} title={mode === 'create' ? 'Masraf gir' : mode === 'edit' ? 'Masrafı düzenle' : 'Masrafı düzelt'}
      description={mode === 'correct' ? 'Değişiklikler gerekçesiyle birlikte kayıt geçmişine yazılır.' : isManager ? 'Tamir, yedek parça, yemek gibi giderleri girin. Sizin girdiğiniz kayıt doğrudan onaylanır.' : 'Tamir, yedek parça, yemek gibi giderleri girin. Kendi cebinizden ödediyseniz hesabınıza alacak yazılır.'}
      footer={<Button className="w-full" size="lg" loading={save.isPending} onClick={submit}>Kaydet</Button>}>
      <div className="space-y-4">
        {isManager && mode !== 'edit' && <DriverSelect value={f.driverId} onChange={set('driverId')} />}
        <FormSection title="Masraf">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Tarih *"><Input type="date" value={f.date} max={todayIso()} onChange={(e) => set('date')(e.target.value)} /></Field>
          <Field label="Tür"><Select value={f.category} onChange={(e) => set('category')(e.target.value)} options={options(L.expenseCategory)} /></Field>
          <Field label="Tutar (TL) *"><NumInput value={f.amount} onChange={(e) => set('amount')(e.target.value)} className="text-lg" /></Field>
          <Field label="Ödeme"><Select value={f.paymentMethod} onChange={(e) => set('paymentMethod')(e.target.value)} options={options(L.paymentMethod)} /></Field>
        </div>
        </FormSection>
        <FormSection title="Nereye ait?" hint="İsteğe bağlı; makine ve şantiye kârlılığına yansır.">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Makine"><Select value={f.machineId} onChange={(e) => set('machineId')(e.target.value)} placeholder="—" options={(lk?.machines ?? []).map((m) => ({ value: m.id, label: m.name }))} /></Field>
          <Field label="Şantiye"><Select value={f.siteId} onChange={(e) => set('siteId')(e.target.value)} placeholder="—" options={(lk?.sites ?? []).map((s) => ({ value: s.id, label: s.name }))} /></Field>
          <Field label="Açıklama" className="col-span-2"><Textarea value={f.description} onChange={(e) => set('description')(e.target.value)} /></Field>
        </div>
        </FormSection>
        <ManagerBlock mode={mode} reason={f.reason} setReason={set('reason')} approve={f.approve} setApprove={set('approve')} />
      </div>
    </Sheet>
  )
}

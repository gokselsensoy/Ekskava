// Biçimlendirme, tarih aralıkları ve Türkçe etiketler.

// Tam lirada ",00" yazılmaz: telefonda büyük tutarlar daha kolay okunur.
const whole = { trailingZeroDisplay: 'stripIfInteger' } as Intl.NumberFormatOptions
const tlFmt = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 2, ...whole })
const unitFmt = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 4, ...whole })
const numFmt = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 })

export const tl = (v?: number | null) => (v === null || v === undefined ? '—' : tlFmt.format(v))
/** Birim fiyat: kuruşun altı da gösterilir (ör. 0,125 ₺/kg). */
export const unitPrice = (v?: number | null) => (v === null || v === undefined ? '—' : unitFmt.format(v))
/** İşin hesaplandığı miktar: saat, sefer, m³ veya kg. */
export const workQuantity = (w: { billingUnit: 'Hour' | 'Trip' | 'CubicMeter' | 'Kilogram'; workedHours: number; tripCount?: number | null; volumeM3?: number | null; weightKg?: number | null }) =>
  ({ Hour: w.workedHours, Trip: w.tripCount ?? 0, CubicMeter: w.volumeM3 ?? 0, Kilogram: w.weightKg ?? 0 })[w.billingUnit]
export const num = (v?: number | null, suffix = '') => (v === null || v === undefined ? '—' : numFmt.format(v) + suffix)
export const hours = (v?: number | null) => num(v, ' sa')

/** "2026-12-19" → "19 Ara 2026" */
export function dateTr(iso?: string | null, withYear = true) {
  if (!iso) return '—'
  const d = new Date(iso.length === 10 ? iso + 'T00:00:00' : iso)
  return d.toLocaleDateString('tr-TR', { day: 'numeric', month: 'short', ...(withYear ? { year: 'numeric' } : {}) })
}
export function dateTimeTr(iso?: string | null) {
  if (!iso) return '—'
  return new Date(iso).toLocaleString('tr-TR', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })
}
export function weekdayTr(iso: string) {
  return new Date(iso + 'T00:00:00').toLocaleDateString('tr-TR', { weekday: 'short' })
}
export const timeShort = (t?: string | null) => (t ? t.slice(0, 5) : '')

/** Yerel tarihi yyyy-MM-dd olarak verir (UTC kaymasız). */
export function isoDate(d: Date) {
  const p = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`
}
export const todayIso = () => isoDate(new Date())

export interface Range { from: string; to: string }
export type RangePreset = 'today' | 'week' | 'month' | 'lastMonth' | 'last30' | 'year'

export function presetRange(p: RangePreset): Range {
  const now = new Date()
  const y = now.getFullYear(), m = now.getMonth()
  switch (p) {
    case 'today': return { from: todayIso(), to: todayIso() }
    case 'week': {
      const day = (now.getDay() + 6) % 7 // Pazartesi = 0
      const start = new Date(y, m, now.getDate() - day)
      return { from: isoDate(start), to: todayIso() }
    }
    case 'month': return { from: isoDate(new Date(y, m, 1)), to: isoDate(new Date(y, m + 1, 0)) }
    case 'lastMonth': return { from: isoDate(new Date(y, m - 1, 1)), to: isoDate(new Date(y, m, 0)) }
    case 'last30': return { from: isoDate(new Date(y, m, now.getDate() - 29)), to: todayIso() }
    case 'year': return { from: isoDate(new Date(y, 0, 1)), to: isoDate(new Date(y, 11, 31)) }
  }
}
export const presetLabels: Record<RangePreset, string> = {
  today: 'Bugün', week: 'Bu hafta', month: 'Bu ay', lastMonth: 'Geçen ay', last30: 'Son 30 gün', year: 'Bu yıl',
}

/** "1,5" veya "1.5" girişini sayıya çevirir; boşsa null. */
export function parseNum(v: string | number | null | undefined): number | null {
  if (v === null || v === undefined) return null
  if (typeof v === 'number') return v
  const s = v.trim().replace(/\s/g, '').replace(',', '.')
  if (!s) return null
  const n = Number(s)
  return Number.isFinite(n) ? n : null
}
export const numStr = (v?: number | null) => (v === null || v === undefined ? '' : String(v).replace('.', ','))

type Dict = Record<string, string>
export const L = {
  role: { Owner: 'Patron', Manager: 'Yönetici', Driver: 'Operatör' } as Dict,
  payType: { Undefined: 'Tanımsız', Hourly: 'Saatlik', Daily: 'Günlük (yevmiye)', Monthly: 'Aylık maaş' } as Dict,
  payUnit: { Hourly: '/saat', Daily: '/gün', Monthly: '/ay', Undefined: '' } as Dict,
  employment: { Employee: 'Kadrolu', Subcontractor: 'Dışarıdan (kiralık)' } as Dict,
  machineType: {
    Excavator: 'Ekskavatör', BackhoeLoader: 'Kazıcı yükleyici (JCB)', WheelLoader: 'Lastikli yükleyici', Dozer: 'Dozer',
    Grader: 'Greyder', Roller: 'Silindir', DumpTruck: 'Kamyon', MiniExcavator: 'Mini ekskavatör', Breaker: 'Kırıcı', Other: 'Diğer',
  } as Dict,
  ownership: { Owned: 'Öz mal', Rented: 'Kiralık' } as Dict,
  meterType: { HourMeter: 'Saatmetre (sa)', Odometer: 'Kilometre (km)' } as Dict,
  meterUnit: { HourMeter: 'sa', Odometer: 'km' } as Dict,
  billingUnit: { Hour: 'Saat', Trip: 'Sefer', CubicMeter: 'Metreküp (m³)', Kilogram: 'Kilogram (kg)' } as Dict,
  billingShort: { Hour: 'sa', Trip: 'sefer', CubicMeter: 'm³', Kilogram: 'kg' } as Dict,
  customerPaymentType: { Payment: 'Ödeme', Advance: 'Peşinat' } as Dict,
  siteStatus: { Active: 'Aktif', OnHold: 'Beklemede', Completed: 'Tamamlandı' } as Dict,
  status: { Pending: 'Onay bekliyor', Approved: 'Onaylandı' } as Dict,
  recordType: { WorkLog: 'Puantaj', FuelEntry: 'Yakıt', Expense: 'Masraf' } as Dict,
  fuelType: { Diesel: 'Motorin', Gasoline: 'Benzin', AdBlue: 'AdBlue' } as Dict,
  paymentMethod: { CompanyCard: 'Şirket kartı', StationAccount: 'İstasyon cari hesap', Cash: 'Nakit (kasadan)', PaidByDriver: 'Operatör kendi cebinden', BankTransfer: 'Havale/EFT' } as Dict,
  expenseCategory: {
    Repair: 'Tamir', Parts: 'Yedek parça', Tire: 'Lastik', DumpFee: 'Döküm sahası ücreti', Toll: 'Köprü/otoyol',
    Transport: 'Nakliye (lowbed)', Food: 'Yemek', Rental: 'Kira', Permit: 'İzin/belge', Insurance: 'Sigorta', Other: 'Diğer',
  } as Dict,
  driverPaymentType: { Advance: 'Avans', Salary: 'Maaş/hakediş ödemesi', Bonus: 'Prim', Deduction: 'Kesinti', Reimbursement: 'Masraf iadesi' } as Dict,
  maintenanceType: { OilChange: 'Yağ değişimi', FilterChange: 'Filtre değişimi', PeriodicService: 'Periyodik bakım', Repair: 'Arıza/tamir', Greasing: 'Gresleme', Tire: 'Lastik', Other: 'Diğer' } as Dict,
  alertMetric: {
    WorkLogHours: 'Günlük çalışma saati', WorkLogMeterDifference: 'Girilen saat ile saatmetre farkı', WorkLogTripCount: 'Sefer sayısı',
    FuelLiters: 'Yakıt litresi (tek alım)', FuelAmount: 'Yakıt tutarı TL (tek alım)', FuelUnitPrice: 'Yakıt litre fiyatı', ExpenseAmount: 'Masraf tutarı TL',
  } as Dict,
  alertMetricUnit: { WorkLogHours: 'saat', WorkLogMeterDifference: 'saat', WorkLogTripCount: 'sefer', FuelLiters: 'litre', FuelAmount: 'TL', FuelUnitPrice: 'TL/lt', ExpenseAmount: 'TL' } as Dict,
  operator: { GreaterThan: 'büyükse', LessThan: 'küçükse' } as Dict,
  severity: { Info: 'Bilgi', Warning: 'Uyarı', Critical: 'Kritik' } as Dict,
  alertStatus: { Open: 'Açık', Resolved: 'Çözüldü', Dismissed: 'Yok sayıldı' } as Dict,
  alertSource: { Rule: 'Kural', ServiceDue: 'Bakım zamanı', MeterRollback: 'Saatmetre geri gitti', MissingRate: 'Ücret tanımsız', DocumentExpiry: 'Belge süresi' } as Dict,
}

export const options = (dict: Dict) => Object.entries(dict).map(([value, label]) => ({ value, label }))
export const label = (dict: Dict, key?: string | null) => (key ? dict[key] ?? key : '—')

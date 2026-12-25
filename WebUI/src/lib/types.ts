// API sözleşmeleri (backend DTO'ları ile birebir). Enum'lar API'den İngilizce isimleriyle gelir/gider.

export type Role = 'Owner' | 'Manager' | 'Driver'
export type PayType = 'Undefined' | 'Hourly' | 'Daily' | 'Monthly'
export type RecordType = 'WorkLog' | 'FuelEntry' | 'Expense'
export type BillingUnit = 'Hour' | 'Trip' | 'CubicMeter' | 'Kilogram'
export type RecordStatus = 'Pending' | 'Approved'

export interface CurrentUser {
  userId: string
  fullName: string
  email: string
  username?: string | null
  role: Role
  driverId?: string | null
  companyId: string
  companyName: string
  companies: LookupItem[]
  mustChangePassword: boolean
  showEarningsToDrivers: boolean
}
export interface AuthResponse { token: string; expiresAt: string; user: CurrentUser }

export interface Paged<T> { items: T[]; pageNumber: number; pageSize: number; totalCount: number; totalPages: number }
export interface PagedWithSummary<T, S> { page: Paged<T>; summary: S }

export interface LookupItem { id: string; name: string }
export interface MachineLookupItem extends LookupItem { type: string; meterType: string; currentMeterReading: number; plateNumber?: string | null; billingUnit: BillingUnit; units: BillingUnit[]; unitPrices?: Partial<Record<BillingUnit, number>> | null }
export interface DriverLookupItem { id: string; name: string; employmentType: string; paidHourly: boolean }
export interface SiteLookupItem extends LookupItem { customerId?: string | null; customerName?: string | null; pricePerTrip?: number | null; isActive: boolean }
export interface Lookups { drivers: DriverLookupItem[]; machines: MachineLookupItem[]; sites: SiteLookupItem[]; allSites: SiteLookupItem[]; customers: LookupItem[] }

export interface WorkLog {
  id: string; driverId: string; driverName: string
  machineId?: string | null; machineName?: string | null; externalMachine?: string | null
  siteId?: string | null; siteName?: string | null
  workDate: string; startTime?: string | null; endTime?: string | null; breakMinutes: number
  workedHours: number; reportedWorkedHours: number
  meterStart?: number | null; meterEnd?: number | null
  tripCount?: number | null; volumeM3?: number | null; weightKg?: number | null; notes?: string | null
  status: RecordStatus; isCorrected: boolean
  payType: PayType; payRate?: number | null; regularHours: number; overtimeHours: number
  driverCost?: number | null; billingUnit: BillingUnit; billingHourlyRate?: number | null; billingAmount?: number | null
  /** Doluysa tutar elle girilmiştir (özel tutar); normal hesapla çıkan tutar. */
  normalBillingAmount?: number | null; normalDriverCost?: number | null
  customerName?: string | null; dieselPrice?: number | null
  paidAmount?: number | null; remainingAmount?: number | null; isSettled: boolean
  isPaid?: boolean | null; openAlertCount: number; createdAt: string
}
export interface WorkLogSummary { count: number; dayCount: number; totalHours: number; overtimeHours: number; driverCost?: number | null; unpaidCost?: number | null; billingAmount?: number | null; trips: number; volumeM3: number; weightKg: number; pendingCount: number }

export interface FuelEntry {
  id: string; driverId?: string | null; driverName?: string | null
  machineId: string; machineName: string; siteId?: string | null; siteName?: string | null
  date: string; fuelType: string; liters: number; unitPrice: number; totalAmount: number
  reportedLiters: number; reportedTotalAmount: number; meterReading?: number | null
  station?: string | null; paymentMethod: string; receiptNumber?: string | null; notes?: string | null
  status: RecordStatus; isCorrected: boolean; isPaid?: boolean | null; openAlertCount: number; createdAt: string
}
export interface FuelSummary { count: number; totalLiters: number; totalAmount: number; averageUnitPrice: number; paidByDriverAmount: number; pendingCount: number }

export interface Expense {
  id: string; driverId?: string | null; driverName?: string | null
  date: string; category: string; amount: number; reportedAmount: number
  machineId?: string | null; machineName?: string | null; siteId?: string | null; siteName?: string | null
  paymentMethod: string; description?: string | null
  status: RecordStatus; isCorrected: boolean; isPaid?: boolean | null; openAlertCount: number; createdAt: string
}
export interface ExpenseSummary { count: number; totalAmount: number; paidByDriverAmount: number; pendingCount: number }

export interface FieldChange { field: string; oldValue?: string | null; newValue?: string | null }
export interface RecordRevision { id: string; changedAt: string; changedByName?: string | null; reason: string; changes: FieldChange[] }

export interface DriverListItem {
  id: string; fullName: string; employmentType: string; subcontractorName?: string | null
  isActive: boolean; hasAccount: boolean; currentPayType?: PayType | null; currentRate?: number | null; licenseExpiryDate?: string | null
}
export interface DriverRate { id: string; effectiveFrom: string; validUntil?: string | null; payType: PayType; amount: number; overtimeEnabled: boolean; standardDailyHours?: number | null; overtimeHourlyRate?: number | null; note?: string | null }
export interface DriverDetail extends DriverListItem { licenseInfo?: string | null; notes?: string | null; userId?: string | null; username?: string | null; email?: string | null; rates: DriverRate[] }

export interface Machine {
  id: string; name: string; type: string; plateNumber?: string | null; brand?: string | null; model?: string | null; year?: number | null
  serialNumber?: string | null; ownership: string; rentalSupplier?: string | null; rentalCostPerHour?: number | null
  billingUnit: BillingUnit; defaultHourlyBillingRate?: number | null; pricePerTrip?: number | null; pricePerM3?: number | null; pricePerKg?: number | null; meterType: string; currentMeterReading: number
  serviceInterval?: number | null; lastServiceMeterReading?: number | null; nextServiceAt?: number | null; remainingToService?: number | null
  inspectionExpiryDate?: string | null; insuranceExpiryDate?: string | null; notes?: string | null; isActive: boolean
}
export interface MaintenanceRecord { id: string; machineId: string; machineName: string; date: string; type: string; meterReading?: number | null; cost: number; performedBy?: string | null; description?: string | null; resetsServiceCounter: boolean }

export interface Customer { id: string; name: string; contactName?: string | null; taxNumber?: string | null; notes?: string | null; activeSiteCount: number }
export interface Site { id: string; name: string; customerId?: string | null; customerName?: string | null; address?: string | null; status: string; startDate?: string | null; endDate?: string | null; dumpSite?: string | null; pricePerTrip?: number | null; notes?: string | null }

export interface DriverPayment { id: string; driverId: string; driverName: string; date: string; type: string; amount: number; method: string; description?: string | null; settlementId?: string | null; isSettlementEntry?: boolean; allocations: { workLogId: string; date: string; machineName?: string | null; siteName?: string | null; amount: number }[]; unallocatedAmount: number }
export interface PayableWorkLog { id: string; date: string; machineName?: string | null; siteName?: string | null; hours: number; tripCount?: number | null; cost: number; normalCost?: number | null; paidAmount: number; remaining: number }
export interface WorkLogPayment { paymentId?: string | null; settlementId?: string | null; date: string; type?: string | null; method: string; amount: number; description?: string | null }
export interface CustomerPayment { id: string; customerId: string; customerName: string; siteId?: string | null; siteName?: string | null; date: string; type: 'Payment' | 'Advance'; amount: number; method: string; description?: string | null }
export interface CustomerPaymentSummary { count: number; totalAmount: number; advanceAmount: number }
export interface DriverPaymentSummary { count: number; totalAdvance: number; totalSalary: number; totalBonus: number; totalDeduction: number; totalReimbursement: number }

export interface AlertRule { id: string; name: string; metric: string; operator: string; threshold: number; severity: string; machineType?: string | null; isActive: boolean; openAlertCount: number }
export interface Alert {
  id: string; source: string; severity: string; title: string; message: string
  recordType?: RecordType | null; recordId?: string | null; driverId?: string | null; driverName?: string | null
  machineId?: string | null; machineName?: string | null; status: string; createdAt: string
  resolvedAt?: string | null; resolvedByName?: string | null; resolutionNote?: string | null
}

export interface UserItem { id: string; fullName: string; email: string; username?: string | null; role: Role; driverId?: string | null; isActive: boolean; isShared: boolean; lastLoginAt?: string | null; createdAt: string }
export interface CompanySettings { id: string; name: string; taxNumber?: string | null; address?: string | null; standardDailyHours: number; overtimeMultiplier: number; showEarningsToDrivers: boolean; serviceDueWarningHours: number; fuelPriceProvinceCode: number }

export interface PeriodTotals { hours: number; workLogCount: number; activeDrivers: number; trips: number; fuelLiters: number; fuelAmount: number; expenseAmount: number; driverCost: number; billingAmount: number }
export interface Dashboard {
  today: string; todayTotals: PeriodTotals; monthTotals: PeriodTotals
  pendingWorkLogs: number; pendingFuelEntries: number; pendingExpenses: number; openAlerts: number; criticalAlerts: number
  last14Days: { date: string; hours: number; fuelLiters: number; fuelAmount: number }[]
  serviceDueMachines: { machineId: string; name: string; currentMeterReading: number; nextServiceAt: number; remaining: number }[]
  driversWithoutLogToday: { driverId: string; fullName: string }[]
  recentAlerts: Alert[]
}
export interface DriverDashboard {
  today: string; driverName: string; todayLogs: WorkLog[]; monthDays: number; monthHours: number; monthOvertimeHours: number
  monthTrips: number; monthFuelLiters: number; pendingRecords: number; correctedRecordsThisMonth: number
  showEarnings: boolean; monthEarnings?: number | null; currentBalance?: number | null; lastMeterReading?: number | null
}

export interface DriverBalance {
  driverId: string; driverName: string; employmentType: string; daysWorked: number; hours: number; overtimeHours: number; trips: number
  workEarnings: number; salaryAccrual: number; reimbursable: number; bonus: number; totalEarned: number
  advance: number; salaryPaid: number; reimbursementPaid: number; deduction: number; totalPaid: number
  openingBalance: number; closingBalance: number; pendingRecords: number
}
export interface DriverStatement {
  from: string; to: string; balance: DriverBalance
  lines: { workLogId: string; date: string; machineName?: string | null; siteName?: string | null; hours: number; overtimeHours: number; tripCount?: number | null; volumeM3?: number | null; weightKg?: number | null; payType: PayType; payRate: number; cost: number; normalCost?: number | null; paidAmount: number; status: RecordStatus; isCorrected: boolean }[]
  reimbursements: { date: string; kind: string; description?: string | null; amount: number; status: RecordStatus }[]
  payments: DriverPayment[]
}
export interface SettlementItems {
  workLogs: { id: string; date: string; machineName?: string | null; siteName?: string | null; hours: number; overtimeHours: number; payType: PayType; payRate: number; amount: number; alreadyPaid: number; normalCost?: number | null; isPending: boolean }[]
  reimbursements: { id: string; recordType: RecordType; date: string; category?: string | null; description?: string | null; amount: number; isPending: boolean }[]
  payments: { id: string; date: string; type: string; amount: number; description?: string | null }[]
}
interface SettlementAmounts {
  driverId: string; driverName: string; periodFrom: string; periodTo: string
  workLogCount: number; workDays: number; workHours: number; workAmount: number; salaryAmount: number
  reimbursementAmount: number; bonusAmount: number; deductedAmount: number
}
export interface SettlementDue extends SettlementAmounts {
  employmentType: string; netAmount: number; hasOpenItems: boolean; pendingCount: number; missingRateCount: number
  hasPrevious: boolean; previousNet: number; includesPrevious: boolean; laterDeductions: number; includesLater: boolean
  companyPaidCount: number; companyPaidAmount: number; alreadyPaidAmount: number; directPaidAmount: number; lastPaidDate?: string | null; items: SettlementItems
}
export interface SettlementDueList { totalDue: number; dueDriverCount: number; totalAlreadyPaid: number; drivers: SettlementDue[] }
export interface Settlement extends SettlementAmounts {
  id: string; paidDate: string; method: string; extraAmount: number; extraReason?: string | null; paidAmount: number; note?: string | null; items?: SettlementItems | null
}
export interface SettlementReport {
  totalAmount: number; settlementAmount: number; extraAmount: number; otherAmount: number
  drivers: { driverId: string; driverName: string; settlementAmount: number; extraAmount: number; otherAmount: number; totalAmount: number }[]
  settlements: Settlement[]
}
export interface PayrollSummary { from: string; to: string; drivers: DriverBalance[]; total: DriverBalance }
export interface MachineReportItem {
  machineId: string; machineName: string; type: string; ownership: string; meterType: string; rentalCostPerHour?: number | null
  currentMeterReading: number; nextServiceAt?: number | null; workDays: number; workedHours: number; meterHours: number; trips: number
  volumeM3: number; weightKg: number; billingUnit: BillingUnit; billingAmount: number; driverCost: number; expenseAmount: number
  fuelLiters: number; fuelAmount: number; maintenanceCost: number; rentalCost: number; litersPerHour?: number | null
  totalCost: number; profit: number; remainingToService?: number | null
}
export interface SiteReportItem {
  siteId: string; siteName: string; customerName?: string | null; status: string; pricePerTrip?: number | null; workDays: number
  hours: number; trips: number; volumeM3: number; weightKg: number; hourlyBilling: number; driverCost: number; fuelAmount: number; expenseAmount: number
  tripBilling: number; totalBilling: number; totalCost: number; profit: number
}
export interface SiteStatement {
  from: string; to: string; siteId?: string | null; siteName?: string | null; customerId?: string | null; customerName?: string | null; pricePerTrip?: number | null
  lines: {
    date: string; siteName?: string | null; machineName?: string | null; machineType?: string | null; driverName: string; startTime?: string | null; endTime?: string | null
    hours: number; tripCount?: number | null; volumeM3?: number | null; weightKg?: number | null; billingUnit: BillingUnit; quantity: number
    billingHourlyRate?: number | null; dieselPrice?: number | null; billingAmount: number; normalBillingAmount?: number | null; status: RecordStatus
  }[]
  machineTotals: { machineName: string; hours: number; trips: number; volumeM3: number; weightKg: number; billingAmount: number }[]
  siteTotals: { siteName: string; hours: number; trips: number; volumeM3: number; weightKg: number; billingAmount: number }[]
  totalHours: number; totalTrips: number; totalVolumeM3: number; totalWeightKg: number
  hourlyBilling: number; tripBilling: number; totalBilling: number; pendingRecords: number
  payments: CustomerPayment[]; openingBalance: number; advanceReceived: number; paymentReceived: number; closingBalance: number; unassignedPayments: number
}
export interface WorkLine {
  id: string; date: string; driverName: string; machineName?: string | null; siteName?: string | null; customerName?: string | null
  hours: number; tripCount?: number | null; billingUnit: BillingUnit; quantity: number; unitPrice?: number | null; billingAmount: number; normalBillingAmount?: number | null; cost: number; normalCost?: number | null; paidAmount: number; status: RecordStatus
}
export interface MachineStatement {
  summary: MachineReportItem; lines: WorkLine[]
  fuel: { date: string; driverName?: string | null; siteName?: string | null; fuelType: string; liters: number; unitPrice: number; amount: number; paymentMethod: string }[]
  maintenance: { date: string; type: string; cost: number; performedBy?: string | null; description?: string | null }[]
}
export interface CustomerBalance { customerId?: string | null; customerName: string; openingBalance: number; billed: number; advanceReceived: number; paymentReceived: number; closingBalance: number }
export interface CustomerBalances { from: string; to: string; customers: CustomerBalance[]; total: CustomerBalance; receivable: number; prepaid: number }
interface AmountByKey { key: string; count: number; amount: number }
export interface Overview {
  from: string; to: string
  billing: number; hourlyBilling: number; tripBilling: number; volumeBilling: number; weightBilling: number; workLogCount: number; hours: number
  driverWork: number; driverSalary: number; driverBonus: number; driverDeduction: number; driverCost: number
  fuelLiters: number; fuelAmount: number; fuelByMethod: AmountByKey[]
  expenseAmount: number; expensesByCategory: AmountByKey[]; expensesByMethod: AmountByKey[]
  maintenanceCost: number; rentalCost: number; totalCost: number; netProfit: number
  customerReceived: number; customerAdvance: number; driverPaid: number; companyPaidFuel: number; companyPaidExpense: number; cashOut: number; netCash: number
  customerReceivable: number; customerPrepaid: number; driverOwed: number
  unpricedWorkLogs: number; workLogsWithoutCustomer: number; pendingWorkLogs: number; customers: CustomerBalance[]
}

export type OperatorEmailStatus = 'New' | 'Existing' | 'AlreadyMember' | 'NotAvailable'

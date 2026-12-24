using Application.Features.AlertRules.DTOs;
using Application.Features.Alerts.DTOs;
using Application.Features.Alerts.Queries.GetAlerts;
using Application.Features.CustomerPayments.DTOs;
using Application.Features.CustomerPayments.Queries.GetCustomerPayments;
using Application.Features.Customers.DTOs;
using Application.Features.Customers.Queries.GetCustomers;
using Application.Features.Dashboard.DTOs;
using Application.Features.DriverPayments.DTOs;
using Application.Features.DriverPayments.Queries.GetDriverPayments;
using Application.Features.Drivers.DTOs;
using Application.Features.Drivers.Queries.GetDrivers;
using Application.Features.Expenses.DTOs;
using Application.Features.Expenses.Queries.GetExpenses;
using Application.Features.FuelEntries.DTOs;
using Application.Features.FuelEntries.Queries.GetFuelEntries;
using Application.Features.Lookups.DTOs;
using Application.Features.Machines.DTOs;
using Application.Features.Machines.Queries.GetMachines;
using Application.Features.Machines.Queries.GetMaintenanceRecords;
using Application.Features.Records.DTOs;
using Application.Features.Reports.DTOs;
using Application.Features.Settlements.DTOs;
using Application.Features.Sites.DTOs;
using Application.Features.Sites.Queries.GetSites;
using Application.Features.Users.DTOs;
using Application.Features.WorkLogs.DTOs;
using Application.Features.WorkLogs.Queries.GetWorkLogs;
using Application.Shared.Pagination;
using Domain.Enums;

namespace Application.Abstractions.QueryRepositories
{
    // CQRS okuma tarafı: Infrastructure'da EF ile DTO'lara doğrudan projeksiyon yapan repository'ler.

    public interface ICompanyQueryRepository
    {
        Task<bool> ShowEarningsToDriversAsync(CancellationToken cancellationToken = default);
    }

    public interface IUserQueryRepository
    {
        Task<List<UserDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    }

    public interface IDriverQueryRepository
    {
        Task<PaginatedResponse<DriverListItemDto>> GetDriversAsync(GetDriversQuery query, CancellationToken cancellationToken = default);
        Task<DriverDetailDto?> GetDriverByIdAsync(Guid id, CancellationToken cancellationToken = default);
    }

    public interface IMachineQueryRepository
    {
        Task<PaginatedResponse<MachineDto>> GetMachinesAsync(GetMachinesQuery query, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<MaintenanceRecordDto>> GetMaintenanceRecordsAsync(GetMaintenanceRecordsQuery query, CancellationToken cancellationToken = default);
    }

    public interface ISiteQueryRepository
    {
        Task<PaginatedResponse<SiteDto>> GetSitesAsync(GetSitesQuery query, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<CustomerDto>> GetCustomersAsync(GetCustomersQuery query, CancellationToken cancellationToken = default);
    }

    public interface ILookupQueryRepository
    {
        Task<LookupsDto> GetLookupsAsync(bool includeManagerLists, Guid? selfDriverId, CancellationToken cancellationToken = default);
    }

    public interface IWorkLogQueryRepository
    {
        Task<PagedResultWithSummary<WorkLogDto, WorkLogSummaryDto>> GetWorkLogsAsync(GetWorkLogsQuery query, CancellationToken cancellationToken = default);
        Task<List<WorkLogPaymentDto>> GetPaymentsAsync(Guid workLogId, CancellationToken cancellationToken = default);
        Task<WorkLogDto?> GetWorkLogByIdAsync(Guid id, CancellationToken cancellationToken = default);
    }

    public interface IFuelEntryQueryRepository
    {
        Task<PagedResultWithSummary<FuelEntryDto, FuelSummaryDto>> GetFuelEntriesAsync(GetFuelEntriesQuery query, CancellationToken cancellationToken = default);
    }

    public interface IExpenseQueryRepository
    {
        Task<PagedResultWithSummary<ExpenseDto, ExpenseSummaryDto>> GetExpensesAsync(GetExpensesQuery query, CancellationToken cancellationToken = default);
    }

    public interface IDriverPaymentQueryRepository
    {
        Task<PagedResultWithSummary<DriverPaymentDto, DriverPaymentSummaryDto>> GetPaymentsAsync(GetDriverPaymentsQuery query, CancellationToken cancellationToken = default);
        Task<List<PayableWorkLogDto>> GetPayableWorkLogsAsync(Guid driverId, Guid? paymentId, CancellationToken cancellationToken = default);
    }

    public interface ICustomerPaymentQueryRepository
    {
        Task<PagedResultWithSummary<CustomerPaymentDto, CustomerPaymentSummaryDto>> GetPaymentsAsync(GetCustomerPaymentsQuery query, CancellationToken cancellationToken = default);
    }

    public interface IRecordRevisionQueryRepository
    {
        Task<List<RecordRevisionDto>> GetRevisionsAsync(RecordType recordType, Guid recordId, CancellationToken cancellationToken = default);
    }

    public interface IAlertQueryRepository
    {
        Task<PaginatedResponse<AlertDto>> GetAlertsAsync(GetAlertsQuery query, CancellationToken cancellationToken = default);
        Task<List<AlertRuleDto>> GetRulesAsync(CancellationToken cancellationToken = default);
        Task<bool> HasOpenAlertAsync(Guid ruleId, Guid recordId, CancellationToken cancellationToken = default);
        /// <summary>Tenant filtresinden bağımsız (job'lar için) açık sistem uyarısı kontrolü.</summary>
        Task<bool> HasOpenSystemAlertAsync(AlertSource source, Guid? driverId, Guid? machineId, CancellationToken cancellationToken = default);
    }

    public interface IReportQueryRepository
    {
        Task<List<DriverInfoRow>> GetDriversAsync(Guid? driverId, CancellationToken cancellationToken = default);
        Task<List<DriverRateRow>> GetDriverRatesAsync(Guid? driverId, CancellationToken cancellationToken = default);
        /// <summary>from null ise başlangıçtan itibaren.</summary>
        Task<List<DriverMoneyRow>> GetDriverMoneyAsync(DateOnly? from, DateOnly to, Guid? driverId, CancellationToken cancellationToken = default);
        Task<List<DriverStatementLineDto>> GetDriverStatementLinesAsync(Guid driverId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<ReimbursementLineDto>> GetReimbursementLinesAsync(Guid driverId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<DriverPaymentDto>> GetPaymentLinesAsync(Guid? driverId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<MachineReportRow>> GetMachineRowsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<SiteReportRow>> GetSiteRowsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<SiteStatementDto?> GetStatementHeaderAsync(Guid? customerId, Guid? siteId, CancellationToken cancellationToken = default);
        /// <summary>Raporların ortak puantaj dökümü.</summary>
        Task<List<WorkLineDto>> GetWorkLinesAsync(WorkLineFilter filter, CancellationToken cancellationToken = default);
        /// <summary>Müşteri/şantiye bazında faturalanan iş toplamı (from null ise başlangıçtan itibaren).</summary>
        Task<List<CustomerMoneyRow>> GetBillingTotalsAsync(DateOnly? from, DateOnly to, bool onlyApproved, CancellationToken cancellationToken = default);
        Task<List<CustomerMoneyRow>> GetCustomerPaymentTotalsAsync(DateOnly? from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<LookupItem>> GetCustomerNamesAsync(CancellationToken cancellationToken = default);
        Task<List<CustomerPaymentDto>> GetCustomerPaymentLinesAsync(DateOnly from, DateOnly to, Guid? customerId, Guid? siteId, CancellationToken cancellationToken = default);
        Task<List<FuelLineDto>> GetFuelLinesAsync(DateOnly from, DateOnly to, Guid? machineId, CancellationToken cancellationToken = default);
        Task<List<ExpenseLineDto>> GetExpenseLinesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<MaintenanceLineDto>> GetMaintenanceLinesAsync(DateOnly from, DateOnly to, Guid? machineId, CancellationToken cancellationToken = default);
    }

    public interface ISettlementQueryRepository
    {
        /// <summary>Kapatılmamış kalemler (to tarihine kadar; ödemelerde tarih sınırı yok), ücretler ve önceki hesap kapatmalar.</summary>
        Task<SettlementSource> GetSourceAsync(Guid? driverId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<SettlementReportDto> GetReportAsync(Guid? driverId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<SettlementDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    }

    public interface IDashboardQueryRepository
    {
        Task<DashboardDto> GetDashboardAsync(DateOnly today, CancellationToken cancellationToken = default);
        Task<DriverDashboardDto> GetDriverDashboardAsync(Guid driverId, DateOnly today, CancellationToken cancellationToken = default);
    }

    public record ServiceDueMachineRow(Guid CompanyId, Guid MachineId, string Name, decimal CurrentMeterReading, decimal NextServiceAt);
    public record ExpiringDocumentRow(Guid CompanyId, Guid? DriverId, Guid? MachineId, string OwnerName, string DocumentName, DateOnly ExpiryDate);

    /// <summary>Job'lar için tüm şirketlerde (tenant filtresiz) arama yapar.</summary>
    public interface IDailyCheckQueryRepository
    {
        Task<List<ServiceDueMachineRow>> GetServiceDueMachinesAsync(CancellationToken cancellationToken = default);
        Task<List<ExpiringDocumentRow>> GetExpiringDocumentsAsync(DateOnly today, DateOnly until, CancellationToken cancellationToken = default);
    }
}

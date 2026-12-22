using Application.Features.Alerts.DTOs;
using Application.Features.WorkLogs.DTOs;

namespace Application.Features.Dashboard.DTOs
{
    public class PeriodTotalsDto
    {
        public decimal Hours { get; set; }
        public int WorkLogCount { get; set; }
        public int ActiveDrivers { get; set; }
        public int Trips { get; set; }
        public decimal FuelLiters { get; set; }
        public decimal FuelAmount { get; set; }
        public decimal ExpenseAmount { get; set; }
        public decimal DriverCost { get; set; }
        public decimal BillingAmount { get; set; }
    }

    public class DailyPointDto
    {
        public DateOnly Date { get; set; }
        public decimal Hours { get; set; }
        public decimal FuelLiters { get; set; }
        public decimal FuelAmount { get; set; }
    }

    public class ServiceDueMachineDto
    {
        public Guid MachineId { get; set; }
        public string Name { get; set; } = default!;
        public decimal CurrentMeterReading { get; set; }
        public decimal NextServiceAt { get; set; }
        public decimal Remaining { get; set; }
    }

    public class DriverNoLogDto
    {
        public Guid DriverId { get; set; }
        public string FullName { get; set; } = default!;
        public string? PhoneNumber { get; set; }
    }

    public class DashboardDto
    {
        public DateOnly Today { get; set; }
        public PeriodTotalsDto TodayTotals { get; set; } = new();
        public PeriodTotalsDto MonthTotals { get; set; } = new();
        public int PendingWorkLogs { get; set; }
        public int PendingFuelEntries { get; set; }
        public int PendingExpenses { get; set; }
        public int OpenAlerts { get; set; }
        public int CriticalAlerts { get; set; }
        public List<DailyPointDto> Last14Days { get; set; } = new();
        public List<ServiceDueMachineDto> ServiceDueMachines { get; set; } = new();
        /// <summary>Hesabı olan ama bugün puantaj girmemiş aktif operatörler.</summary>
        public List<DriverNoLogDto> DriversWithoutLogToday { get; set; } = new();
        public List<AlertDto> RecentAlerts { get; set; } = new();
    }

    public class DriverDashboardDto
    {
        public DateOnly Today { get; set; }
        public string DriverName { get; set; } = default!;
        public List<WorkLogDto> TodayLogs { get; set; } = new();
        public int MonthDays { get; set; }
        public decimal MonthHours { get; set; }
        public decimal MonthOvertimeHours { get; set; }
        public int MonthTrips { get; set; }
        public decimal MonthFuelLiters { get; set; }
        public int PendingRecords { get; set; }
        public int CorrectedRecordsThisMonth { get; set; }
        public bool ShowEarnings { get; set; }
        public decimal? MonthEarnings { get; set; }
        public decimal? CurrentBalance { get; set; }
        public decimal? LastMeterReading { get; set; }
    }
}

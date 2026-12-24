namespace Application.Features.WorkLogs.DTOs
{
    /// <summary>Operatöre müşteri fatura bilgisi hiç, kazanç bilgisi ise şirket ayarına göre gösterilir.</summary>
    public static class WorkLogVisibility
    {
        public static void HideForDriver(WorkLogDto dto, bool showEarnings)
        {
            dto.BillingAmount = null;
            dto.BillingHourlyRate = null;
            dto.CustomerName = null;
            if (!showEarnings)
            {
                dto.DriverCost = null;
                dto.PayRate = null;
                dto.IsPaid = null;
                dto.PaidAmount = null;
                dto.RemainingAmount = null;
            }
        }

        public static void HideForDriver(WorkLogSummaryDto dto, bool showEarnings)
        {
            dto.BillingAmount = null;
            if (showEarnings) return;
            dto.DriverCost = null;
            dto.UnpaidCost = null;
        }
    }
}

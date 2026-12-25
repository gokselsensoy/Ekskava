using Application.Features.WorkLogs.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.WorkLogs.Queries.GetWorkLogs
{
    public class GetWorkLogsQuery : PaginatedRequest, IRequest<PagedResultWithSummary<WorkLogDto, WorkLogSummaryDto>>
    {
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public Guid? DriverId { get; set; }
        public Guid? MachineId { get; set; }
        public Guid? SiteId { get; set; }
        public RecordStatus? Status { get; set; }
        /// <summary>true: operatöre ödenmiş; false: operatöre ödenecek.</summary>
        public bool? Paid { get; set; }
        public bool OnlyCorrected { get; set; }
        public bool OnlyWithOpenAlerts { get; set; }
        /// <summary>Müşteri fiyatı girilmemiş, tutarı 0 kalan puantajlar (yalnızca yönetici).</summary>
        public bool OnlyUnpriced { get; set; }
    }
}

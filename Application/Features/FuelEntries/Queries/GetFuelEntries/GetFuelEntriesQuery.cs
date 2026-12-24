using Application.Features.FuelEntries.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.FuelEntries.Queries.GetFuelEntries
{
    public class GetFuelEntriesQuery : PaginatedRequest, IRequest<PagedResultWithSummary<FuelEntryDto, FuelSummaryDto>>
    {
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public Guid? DriverId { get; set; }
        public Guid? MachineId { get; set; }
        public Guid? SiteId { get; set; }
        public RecordStatus? Status { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }
        /// <summary>true: operatöre ödenmiş; false: operatöre ödenecek.</summary>
        public bool? Paid { get; set; }
        public bool OnlyCorrected { get; set; }
        public bool OnlyWithOpenAlerts { get; set; }
        public Guid? Id { get; set; }
    }
}

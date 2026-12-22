using Application.Features.DriverPayments.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.DriverPayments.Queries.GetDriverPayments
{
    public class GetDriverPaymentsQuery : PaginatedRequest, IRequest<PagedResultWithSummary<DriverPaymentDto, DriverPaymentSummaryDto>>
    {
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public Guid? DriverId { get; set; }
        public DriverPaymentType? Type { get; set; }
    }
}

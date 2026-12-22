using Application.Features.Reports.DTOs;
using MediatR;

namespace Application.Features.Reports.Queries.GetPayrollSummary
{
    /// <summary>Tüm operatörlerin dönem hakediş / ödeme / bakiye özeti (aylık ödeme takibi).</summary>
    public class GetPayrollSummaryQuery : DateRangeQuery, IRequest<PayrollSummaryDto>
    {
        public bool IncludeInactive { get; set; }
    }

    public class GetPayrollSummaryQueryValidator : DateRangeQueryValidator<GetPayrollSummaryQuery> { }
}

using Application.Features.Reports.DTOs;
using MediatR;

namespace Application.Features.Reports.Queries.GetSiteReport
{
    /// <summary>Şantiye/iş bazında gelir-gider ve kârlılık.</summary>
    public class GetSiteReportQuery : DateRangeQuery, IRequest<SiteReportDto> { }

    public class GetSiteReportQueryValidator : DateRangeQueryValidator<GetSiteReportQuery> { }
}

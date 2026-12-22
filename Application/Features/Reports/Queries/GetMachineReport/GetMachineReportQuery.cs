using Application.Features.Reports.DTOs;
using MediatR;

namespace Application.Features.Reports.Queries.GetMachineReport
{
    /// <summary>Makine bazında çalışma saati, yakıt tüketimi (L/saat), bakım/masraf ve kârlılık.</summary>
    public class GetMachineReportQuery : DateRangeQuery, IRequest<MachineReportDto> { }

    public class GetMachineReportQueryValidator : DateRangeQueryValidator<GetMachineReportQuery> { }
}

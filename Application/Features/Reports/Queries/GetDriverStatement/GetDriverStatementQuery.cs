using Application.Features.Reports.DTOs;
using MediatR;

namespace Application.Features.Reports.Queries.GetDriverStatement
{
    public class GetDriverStatementQuery : DateRangeQuery, IRequest<DriverStatementDto>
    {
        /// <summary>Operatör kendi ekstresini isterken boş bırakır.</summary>
        public Guid? DriverId { get; set; }
    }

    public class GetDriverStatementQueryValidator : DateRangeQueryValidator<GetDriverStatementQuery> { }
}

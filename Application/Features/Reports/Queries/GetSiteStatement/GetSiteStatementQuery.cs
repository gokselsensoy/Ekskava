using Application.Features.Reports.DTOs;
using FluentValidation;
using MediatR;

namespace Application.Features.Reports.Queries.GetSiteStatement
{
    /// <summary>Müşteriye verilecek hakediş dökümü: tek şantiye veya müşterinin tüm şantiyeleri.</summary>
    public class GetSiteStatementQuery : DateRangeQuery, IRequest<SiteStatementDto>
    {
        public Guid? CustomerId { get; set; }
        public Guid? SiteId { get; set; }
        public bool OnlyApproved { get; set; }
    }

    public class GetSiteStatementQueryValidator : DateRangeQueryValidator<GetSiteStatementQuery>
    {
        public GetSiteStatementQueryValidator()
        {
            RuleFor(x => x).Must(x => x.CustomerId.HasValue || x.SiteId.HasValue).WithName("CustomerId").WithMessage("Müşteri veya şantiye seçilmelidir.");
        }
    }
}

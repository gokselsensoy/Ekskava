using Application.Features.Reports.DTOs;
using FluentValidation;
using MediatR;

namespace Application.Features.Reports.Queries.GetSiteStatement
{
    /// <summary>Müşteriye verilecek şantiye hakediş dökümü.</summary>
    public class GetSiteStatementQuery : DateRangeQuery, IRequest<SiteStatementDto>
    {
        public Guid SiteId { get; set; }
        public bool OnlyApproved { get; set; }
    }

    public class GetSiteStatementQueryValidator : DateRangeQueryValidator<GetSiteStatementQuery>
    {
        public GetSiteStatementQueryValidator()
        {
            RuleFor(x => x.SiteId).NotEmpty().WithMessage("Şantiye seçilmelidir.");
        }
    }
}

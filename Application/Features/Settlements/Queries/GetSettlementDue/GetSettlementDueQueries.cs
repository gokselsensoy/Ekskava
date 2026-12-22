using Application.Features.Reports.Queries;
using Application.Features.Settlements.DTOs;
using MediatR;

namespace Application.Features.Settlements.Queries.GetSettlementDue
{
    /// <summary>Seçilen dönem için tüm operatörlere ödenecekler.</summary>
    public class GetSettlementDueListQuery : DateRangeQuery, IRequest<SettlementDueListDto> { }
    public class GetSettlementDueListQueryValidator : DateRangeQueryValidator<GetSettlementDueListQuery> { }

    /// <summary>Tek operatörün ödeme dökümü (ödeme ekranı).</summary>
    public class GetSettlementDueQuery : DateRangeQuery, IRequest<SettlementDueDto>
    {
        public Guid DriverId { get; set; }
        /// <summary>null: otomatik (yalnızca eski avans kaldıysa dahil edilir).</summary>
        public bool? IncludePrevious { get; set; }
        public bool IncludeLater { get; set; }
    }
    public class GetSettlementDueQueryValidator : DateRangeQueryValidator<GetSettlementDueQuery> { }
}

using Application.Features.Sites.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.Sites.Queries.GetSites
{
    public class GetSitesQuery : PaginatedRequest, IRequest<PaginatedResponse<SiteDto>>
    {
        public string? Search { get; set; }
        public SiteStatus? Status { get; set; }
        public Guid? CustomerId { get; set; }
    }
}

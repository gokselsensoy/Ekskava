using Application.Features.Customers.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Customers.Queries.GetCustomers
{
    public class GetCustomersQuery : PaginatedRequest, IRequest<PaginatedResponse<CustomerDto>>
    {
        public string? Search { get; set; }
    }
}

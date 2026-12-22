using Application.Features.WorkLogs.DTOs;
using MediatR;

namespace Application.Features.WorkLogs.Queries.GetWorkLogById
{
    public class GetWorkLogByIdQuery : IRequest<WorkLogDto>
    {
        public Guid Id { get; set; }
    }
}

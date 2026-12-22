using Application.Features.Records.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Features.Records.Queries.GetRecordRevisions
{
    public class GetRecordRevisionsQuery : IRequest<List<RecordRevisionDto>>
    {
        public RecordType RecordType { get; set; }
        public Guid RecordId { get; set; }
    }
}

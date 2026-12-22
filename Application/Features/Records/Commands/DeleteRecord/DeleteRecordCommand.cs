using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Records.Commands.DeleteRecord
{
    public class DeleteRecordCommand : ICommand
    {
        public RecordType RecordType { get; set; }
        public Guid Id { get; set; }
    }
}

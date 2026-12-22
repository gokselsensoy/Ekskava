using Application.Abstractions.Messaging;
using Domain.Enums;
using FluentValidation;

namespace Application.Features.Records.Commands.ApproveRecords
{
    /// <summary>Toplu onay (veya onayı geri alma). Onaylanan kaydı operatör artık değiştiremez.</summary>
    public class ApproveRecordsCommand : ICommand<int>
    {
        public RecordType RecordType { get; set; }
        public List<Guid> Ids { get; set; } = new();
        public bool Approve { get; set; } = true;
    }

    public class ApproveRecordsCommandValidator : AbstractValidator<ApproveRecordsCommand>
    {
        public ApproveRecordsCommandValidator()
        {
            RuleFor(x => x.RecordType).IsInEnum();
            RuleFor(x => x.Ids).NotEmpty().Must(x => x.Count <= 500).WithMessage("En az 1, en fazla 500 kayıt seçilmelidir.");
        }
    }
}

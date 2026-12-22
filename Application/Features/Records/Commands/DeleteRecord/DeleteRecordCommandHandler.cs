using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Records.Services;
using Application.Shared.Security;
using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Records.Commands.DeleteRecord
{
    /// <summary>Soft delete. Operatör sadece kendi onaylanmamış kaydını silebilir.</summary>
    public class DeleteRecordCommandHandler : IRequestHandler<DeleteRecordCommand>
    {
        private readonly RecordLoader _loader;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteRecordCommandHandler(RecordLoader loader, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _loader = loader;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteRecordCommand request, CancellationToken cancellationToken)
        {
            var record = await _loader.GetAsync(request.RecordType, request.Id, cancellationToken)
                         ?? throw new NotFoundException(request.RecordType.ToString(), request.Id);

            if (!_currentUser.IsManager())
            {
                if (record.GetOwnerDriverId() != _currentUser.RequireDriverId()) throw new ForbiddenAccessException("Bu kayıt size ait değil.");
                if (record.Status == RecordStatus.Approved) throw new BusinessRuleException("Onaylanmış kayıt silinemez.");
            }

            record.EnsureNotSettled();
            _loader.Delete(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

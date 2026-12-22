using Application.Abstractions.Services;
using Domain.Entities;
using Domain.Events;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Records.EventHandlers
{
    /// <summary>Düzeltmeyi değiştirilemez değişiklik geçmişine yazar (aynı transaction içinde).</summary>
    public class WriteRevisionOnRecordCorrectedHandler : INotificationHandler<RecordCorrectedDomainEvent>
    {
        private readonly IRepository<RecordRevision> _repository;
        private readonly ICurrentUserService _currentUser;

        public WriteRevisionOnRecordCorrectedHandler(IRepository<RecordRevision> repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task Handle(RecordCorrectedDomainEvent e, CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId == Guid.Empty ? (Guid?)null : _currentUser.UserId;
            _repository.Add(RecordRevision.Create(e.CompanyId, e.RecordType, e.RecordId, userId, e.Reason, e.Changes));
            return Task.CompletedTask;
        }
    }
}

using Application.Abstractions.Messaging;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Settlements.Commands.UndoSettlement
{
    /// <summary>Hesap kapatmayı geri alır: kayıtlar yeniden "ödenmedi" olur, avanslar tekrar düşülebilir.</summary>
    public class UndoSettlementCommand : ICommand
    {
        public Guid Id { get; set; }
    }

    public class UndoSettlementCommandHandler : IRequestHandler<UndoSettlementCommand>
    {
        private readonly IDriverSettlementRepository _repository;
        private readonly IRepository<DriverPayment> _paymentRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UndoSettlementCommandHandler(IDriverSettlementRepository repository, IRepository<DriverPayment> paymentRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _paymentRepository = paymentRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UndoSettlementCommand request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var settlement = await _repository.GetByIdAsync(request.Id, ct) ?? throw new NotFoundException(nameof(DriverSettlement), request.Id);
            var records = await _repository.GetSettledRecordsAsync(settlement.Id, ct);
            foreach (var record in records.Records) record.ClearSettlement();
            foreach (var payment in records.Payments)
            {
                if (payment.IsSettlementEntry) _paymentRepository.Delete(payment);
                else payment.ClearSettlement();
            }
            _repository.Delete(settlement);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }
}

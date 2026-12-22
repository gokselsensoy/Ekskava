using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Settlements.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Settlements.Commands.CreateSettlement
{
    public class CreateSettlementCommandHandler : IRequestHandler<CreateSettlementCommand, Guid>
    {
        private readonly ISettlementQueryRepository _queryRepository;
        private readonly IDriverSettlementRepository _repository;
        private readonly IRepository<DriverPayment> _paymentRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateSettlementCommandHandler(ISettlementQueryRepository queryRepository, IDriverSettlementRepository repository,
            IRepository<DriverPayment> paymentRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _queryRepository = queryRepository;
            _repository = repository;
            _paymentRepository = paymentRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateSettlementCommand r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            // Tutar istemciden alınmaz; kayıtlardan yeniden hesaplanır.
            var source = await _queryRepository.GetSourceAsync(r.DriverId, r.From, r.To, ct);
            var due = SettlementCalculator.BuildAll(source, r.From, r.To, r.IncludePrevious, r.IncludeLater).FirstOrDefault()
                      ?? throw new NotFoundException(nameof(Driver), r.DriverId);

            if (due.NetAmount != r.ExpectedNetAmount)
                throw new BusinessRuleException($"Siz bakarken kayıtlar değişti, yeni tutar {due.NetAmount:0.00} TL. Kontrol edip tekrar deneyin.");
            if (!due.HasOpenItems && r.ExtraAmount <= 0)
                throw new BusinessRuleException("Bu dönemde ödenecek kayıt yok.");

            var settlement = DriverSettlement.Create(_currentUser.RequireCompanyId(), r.DriverId, due.PeriodFrom, due.PeriodTo, r.PaidDate,
                r.Method, SettlementCalculator.ToTotals(due), r.ExtraAmount, r.ExtraReason, r.Note);
            _repository.Add(settlement);

            var records = await _repository.GetRecordsAsync(
                due.Items.WorkLogs.Select(x => x.Id).ToList(),
                due.Items.Reimbursements.Where(x => x.RecordType == RecordType.FuelEntry).Select(x => x.Id).ToList(),
                due.Items.Reimbursements.Where(x => x.RecordType == RecordType.Expense).Select(x => x.Id).ToList(),
                due.Items.Payments.Select(x => x.Id).ToList(), ct);

            foreach (var record in records.Records)
            {
                record.Approve(_currentUser.UserId); // ödenen kayıt onaylanmış sayılır
                record.MarkSettled(settlement.Id);
            }
            foreach (var payment in records.Payments) payment.MarkSettled(settlement.Id);
            foreach (var entry in settlement.CreateLedgerEntries()) _paymentRepository.Add(entry);

            await _unitOfWork.SaveChangesAsync(ct);
            return settlement.Id;
        }
    }
}

using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.DriverPayments.DTOs;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;

namespace Application.Features.DriverPayments.Services
{
    /// <summary>Operatör ödemesini puantajlara dağıtır / dağıtımı geri alır; iki tarafı birlikte günceller.</summary>
    public class PaymentAllocationService
    {
        private readonly IWorkLogRepository _workLogs;
        private readonly ICurrentUserService _currentUser;

        public PaymentAllocationService(IWorkLogRepository workLogs, ICurrentUserService currentUser)
        {
            _workLogs = workLogs;
            _currentUser = currentUser;
        }

        public async Task ApplyAsync(DriverPayment payment, IReadOnlyCollection<PaymentAllocationInput> allocations, CancellationToken ct)
        {
            if (allocations.Count == 0) return;
            var logs = (await _workLogs.GetByIdsAsync(allocations.Select(a => a.WorkLogId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);
            foreach (var a in allocations)
            {
                var log = logs.GetValueOrDefault(a.WorkLogId) ?? throw new NotFoundException(nameof(WorkLog), a.WorkLogId);
                if (log.DriverId != payment.DriverId) throw new BusinessRuleException("Seçilen puantaj bu operatöre ait değil.");
                var amount = Math.Round(a.Amount, 2);
                payment.AllocateTo(log.Id, amount);
                log.AddPayment(amount, _currentUser.UserId);
            }
        }

        public async Task ReleaseAsync(DriverPayment payment, CancellationToken ct)
        {
            if (payment.Allocations.Count == 0) return;
            var logs = (await _workLogs.GetByIdsAsync(payment.Allocations.Select(a => a.WorkLogId).ToList(), ct)).ToDictionary(x => x.Id);
            foreach (var a in payment.Allocations)
                if (logs.TryGetValue(a.WorkLogId, out var log)) log.RemovePayment(a.Amount);
            payment.ClearAllocations();
        }
    }
}

using Application.Abstractions.Services;
using Application.Shared;
using Domain.Entities;
using Domain.Events;
using Domain.SeedWork;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Records.EventHandlers
{
    /// <summary>
    /// Kayıt girildiğinde yönetici panelini, kayıt düzeltildiğinde ilgili operatörü SignalR ile bilgilendirir.
    /// </summary>
    public class RecordNotificationHandlers :
        INotificationHandler<RecordSubmittedDomainEvent>,
        INotificationHandler<RecordCorrectedDomainEvent>
    {
        private readonly INotificationService _notificationService;
        private readonly IRepository<Driver> _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<RecordNotificationHandlers> _logger;

        public RecordNotificationHandlers(INotificationService notificationService, IRepository<Driver> driverRepository,
            ICurrentUserService currentUser, ILogger<RecordNotificationHandlers> logger)
        {
            _notificationService = notificationService;
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task Handle(RecordSubmittedDomainEvent e, CancellationToken ct)
        {
            await SafeSend(() => _notificationService.SendNotificationToGroupAsync(NotificationGroups.CompanyManagers(e.CompanyId),
                "RecordSubmitted", new { RecordType = e.RecordType.ToString(), e.RecordId, e.DriverId, e.IsUpdate }));
        }

        public async Task Handle(RecordCorrectedDomainEvent e, CancellationToken ct)
        {
            if (e.DriverId is not { } driverId) return;
            var driver = await _driverRepository.GetByIdAsync(driverId, ct);
            if (driver?.UserId is not { } userId || userId == _currentUser.UserId) return;

            await SafeSend(() => _notificationService.SendNotificationToUserAsync(NotificationGroups.User(userId), "RecordCorrected",
                new
                {
                    RecordType = e.RecordType.ToString(),
                    e.RecordId,
                    Title = $"{Labels.Of(e.RecordType)} kaydınız düzeltildi",
                    Message = $"Gerekçe: {e.Reason}",
                    Changes = e.Changes
                }));
        }

        private async Task SafeSend(Func<Task> send)
        {
            try { await send(); }
            catch (Exception ex) { _logger.LogWarning(ex, "SignalR bildirimi gönderilemedi."); }
        }
    }
}

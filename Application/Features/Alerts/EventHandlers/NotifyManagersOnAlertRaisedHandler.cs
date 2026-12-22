using Application.Abstractions.Services;
using Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Alerts.EventHandlers
{
    /// <summary>Yeni uyarıyı SignalR ile şirket yöneticilerine anlık iletir.</summary>
    public class NotifyManagersOnAlertRaisedHandler : INotificationHandler<AlertRaisedDomainEvent>
    {
        private readonly INotificationService _notificationService;
        private readonly ILogger<NotifyManagersOnAlertRaisedHandler> _logger;

        public NotifyManagersOnAlertRaisedHandler(INotificationService notificationService, ILogger<NotifyManagersOnAlertRaisedHandler> logger)
        {
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task Handle(AlertRaisedDomainEvent e, CancellationToken cancellationToken)
        {
            try
            {
                await _notificationService.SendNotificationToGroupAsync(NotificationGroups.CompanyManagers(e.CompanyId), "AlertRaised",
                    new { e.AlertId, Severity = e.Severity.ToString(), e.Title, e.Message });
            }
            catch (Exception ex)
            {
                // Bildirim gönderilemese bile ana işlem durmamalı.
                _logger.LogWarning(ex, "Uyarı bildirimi gönderilemedi. AlertId: {AlertId}", e.AlertId);
            }
        }
    }
}

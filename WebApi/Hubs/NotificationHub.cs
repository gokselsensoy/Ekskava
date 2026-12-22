using Application.Abstractions.Services;
using Application.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WebApi.Hubs
{
    /// <summary>
    /// Bağlanan kullanıcıyı kendi grubuna ("user:{id}") ve yöneticiyse şirketinin yönetici grubuna ekler.
    /// İstemciler: AlertRaised, RecordSubmitted, RecordCorrected metotlarını dinler.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly ICurrentUserService _currentUser;

        public NotificationHub(ICurrentUserService currentUser)
        {
            _currentUser = currentUser;
        }

        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.User(_currentUser.UserId));
            if (_currentUser.IsManager() && _currentUser.CompanyId is { } companyId)
                await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.CompanyManagers(companyId));

            await base.OnConnectedAsync();
        }
    }
}

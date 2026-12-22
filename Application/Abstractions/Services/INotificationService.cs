namespace Application.Abstractions.Services
{
    public interface INotificationService
    {
        Task SendNotificationToUserAsync(string userId, string methodName, object payload);
        Task SendNotificationToAllAsync(string methodName, object payload);
        Task SendNotificationToGroupAsync(string groupName, string methodName, object payload);
    }

    /// <summary>SignalR grup adları.</summary>
    public static class NotificationGroups
    {
        public static string CompanyManagers(Guid companyId) => $"company:{companyId}:managers";
        public static string User(Guid userId) => $"user:{userId}";
    }
}

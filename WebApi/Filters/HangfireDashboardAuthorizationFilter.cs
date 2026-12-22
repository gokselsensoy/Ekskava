using Hangfire.Dashboard;

namespace WebApi.Filters
{
    /// <summary>Hangfire paneli sadece localhost'tan (geliştirme / sunucu içi) erişilebilir.</summary>
    public class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            var http = context.GetHttpContext();
            var remote = http.Connection.RemoteIpAddress;
            return remote is not null && System.Net.IPAddress.IsLoopback(remote);
        }
    }
}

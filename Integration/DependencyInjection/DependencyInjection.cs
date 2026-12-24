using Application.Abstractions.Services;
using Integration.Services;
using Integration.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Integration.DependencyInjection
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddIntegrationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, CurrentUserService>();

            services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
            services.AddHttpClient<IFuelPriceClient, OpetFuelPriceClient>(c =>
            {
                c.BaseAddress = new Uri("https://api.opet.com.tr/");
                c.Timeout = TimeSpan.FromSeconds(60); // servis yavaş; yalnızca arka plan işi bekler
                c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; FuelPriceClient/1.0)");
            });
            services.AddSingleton<IExcelRenderer, ExcelRenderer>();
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddSingleton<IJwtTokenService, JwtTokenService>();

            // Buraya SMS (operatöre şifre gönderimi), e-posta, dosya depolama (fiş fotoğrafı) servisleri eklenecek.

            return services;
        }
    }
}

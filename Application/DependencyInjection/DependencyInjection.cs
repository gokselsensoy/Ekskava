using Application.Features.Alerts.Jobs;
using Application.Features.DriverPayments.Services;
using Application.Features.FuelPrices;
using Application.Features.Records.Services;
using Application.Features.Users.Services;
using Application.Pipelines;
using Application.Pipelines.Application.Pipelines;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Application.DependencyInjection
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration? configuration = null)
        {
            var licenseKey = configuration?["LuckyPennySoftware:LicenseKey"];

            services.AddAutoMapper(cfg =>
            {
                if (!string.IsNullOrWhiteSpace(licenseKey)) cfg.LicenseKey = licenseKey;
            }, Assembly.GetExecutingAssembly());
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            services.AddMediatR(cfg =>
            {
                if (!string.IsNullOrWhiteSpace(licenseKey)) cfg.LicenseKey = licenseKey;
                cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            });

            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceLoggingPipelineBehaviour<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CachingPipelineBehaviour<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationPipelineBehaviour<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionPipelineBehaviour<,>));

            services.AddScoped<RecordLoader>();
            services.AddScoped<OperatorAccountService>();
            services.AddScoped<DailyChecksJob>();
            services.AddScoped<PaymentAllocationService>();
            services.AddScoped<DieselPriceService>();
            services.AddScoped<FuelPriceJob>();

            return services;
        }
    }
}

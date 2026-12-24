using Application.Abstractions.QueryRepositories;
using Domain.Repositories;
using Domain.SeedWork;
using Infrastructure.Persistence.Context;
using Infrastructure.Persistence.Interceptors;
using Infrastructure.Persistence.QueryRepositories;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DependencyInjection
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddScoped<AuditableEntityInterceptor>();

            services.AddDbContext<ApplicationDbContext>((sp, options) =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")) // UseSqlServer olursa SqlServer paketini indir.
                       .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

            services.AddScoped<IUnitOfWork>(sp =>
                sp.GetRequiredService<ApplicationDbContext>());

            // Command tarafı (aggregate repository'leri)
            services.AddScoped(typeof(IRepository<>), typeof(BaseRepository<>));
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICompanyMemberRepository, CompanyMemberRepository>();
            services.AddScoped<IDriverRepository, DriverRepository>();
            services.AddScoped<IAlertRuleRepository, AlertRuleRepository>();
            services.AddScoped<IWorkLogRepository, WorkLogRepository>();
            services.AddScoped<IDriverPaymentRepository, DriverPaymentRepository>();
            services.AddScoped<ICustomerPaymentRepository, CustomerPaymentRepository>();
            services.AddScoped<IFuelPriceRepository, FuelPriceRepository>();
            services.AddScoped<IDriverSettlementRepository, DriverSettlementRepository>();

            // Query tarafı (DTO projeksiyonları)
            services.AddScoped<ICompanyQueryRepository, CompanyQueryRepository>();
            services.AddScoped<IUserQueryRepository, UserQueryRepository>();
            services.AddScoped<IDriverQueryRepository, DriverQueryRepository>();
            services.AddScoped<IMachineQueryRepository, MachineQueryRepository>();
            services.AddScoped<ISiteQueryRepository, SiteQueryRepository>();
            services.AddScoped<ILookupQueryRepository, LookupQueryRepository>();
            services.AddScoped<IWorkLogQueryRepository, WorkLogQueryRepository>();
            services.AddScoped<IFuelEntryQueryRepository, FuelEntryQueryRepository>();
            services.AddScoped<IExpenseQueryRepository, ExpenseQueryRepository>();
            services.AddScoped<IDriverPaymentQueryRepository, DriverPaymentQueryRepository>();
            services.AddScoped<ICustomerPaymentQueryRepository, CustomerPaymentQueryRepository>();
            services.AddScoped<IRecordRevisionQueryRepository, RecordRevisionQueryRepository>();
            services.AddScoped<IAlertQueryRepository, AlertQueryRepository>();
            services.AddScoped<IReportQueryRepository, ReportQueryRepository>();
            services.AddScoped<ISettlementQueryRepository, SettlementQueryRepository>();
            services.AddScoped<IDashboardQueryRepository, DashboardQueryRepository>();
            services.AddScoped<IDailyCheckQueryRepository, DailyCheckQueryRepository>();

            return services;
        }
    }
}

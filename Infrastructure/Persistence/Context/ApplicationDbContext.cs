using Application.Abstractions.Services;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Expressions;
using System.Reflection;

namespace Infrastructure.Persistence.Context
{
    public class ApplicationDbContext : DbContext, IUnitOfWork
    {
        private readonly IPublisher _publisher;
        private readonly ICurrentUserService _currentUserService;
        private IDbContextTransaction? _currentTransaction;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IPublisher publisher, ICurrentUserService currentUserService) : base(options)
        {
            _publisher = publisher;
            _currentUserService = currentUserService;
        }

        /// <summary>Tenant query filter'ı bu değeri kullanır (EF her context örneği için parametreleştirir).</summary>
        public Guid? CurrentCompanyId => _currentUserService.CompanyId;

        #region UnitOfWork
        public bool HasActiveTransaction => _currentTransaction != null;

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_currentTransaction != null)
            {
                // Zaten bir transaction varsa (iç içe çağrılırsa) bir şey yapma
                return;
            }

            _currentTransaction = await Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (_currentTransaction == null)
                    throw new InvalidOperationException("Aktif bir transaction bulunamadı.");

                await _currentTransaction.CommitAsync(cancellationToken);
            }
            finally
            {
                if (_currentTransaction != null)
                {
                    await _currentTransaction.DisposeAsync();
                    _currentTransaction = null;
                }
            }
        }

        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (_currentTransaction == null)
                    throw new InvalidOperationException("Aktif bir transaction bulunamadı.");

                await _currentTransaction.RollbackAsync(cancellationToken);
            }
            finally
            {
                if (_currentTransaction != null)
                {
                    await _currentTransaction.DisposeAsync();
                    _currentTransaction = null;
                }
            }
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await PublishDomainEventsAsync(cancellationToken);
            return await base.SaveChangesAsync(cancellationToken);
        }
        #endregion

        public DbSet<Company> Companies => Set<Company>();
        public DbSet<User> Users => Set<User>();
        public DbSet<CompanyMember> CompanyMembers => Set<CompanyMember>();
        public DbSet<Driver> Drivers => Set<Driver>();
        public DbSet<DriverRate> DriverRates => Set<DriverRate>();
        public DbSet<Machine> Machines => Set<Machine>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Site> Sites => Set<Site>();
        public DbSet<WorkLog> WorkLogs => Set<WorkLog>();
        public DbSet<FuelEntry> FuelEntries => Set<FuelEntry>();
        public DbSet<Expense> Expenses => Set<Expense>();
        public DbSet<DriverPayment> DriverPayments => Set<DriverPayment>();
        public DbSet<WorkLogPayment> WorkLogPayments => Set<WorkLogPayment>();
        public DbSet<CustomerPayment> CustomerPayments => Set<CustomerPayment>();
        public DbSet<FuelPrice> FuelPrices => Set<FuelPrice>();
        public DbSet<DriverSettlement> DriverSettlements => Set<DriverSettlement>();
        public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
        public DbSet<AlertRule> AlertRules => Set<AlertRule>();
        public DbSet<Alert> Alerts => Set<Alert>();
        public DbSet<RecordRevision> RecordRevisions => Set<RecordRevision>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
            configurationBuilder.Properties<string>().HaveMaxLength(500);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Önce Assembly konfigürasyonlarını uygula
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            base.OnModelCreating(modelBuilder);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (entityType.IsOwned()) continue;
                var clrType = entityType.ClrType;

                // Id'ler domain'de (Guid.NewGuid) üretilir. Aksi halde aggregate koleksiyonuna eklenen
                // yeni alt varlıklar (örn. DriverRate) EF tarafından "Modified" sanılır ve UPDATE atılır.
                var idProperty = entityType.FindProperty("Id");
                if (idProperty != null && idProperty.ClrType == typeof(Guid))
                    modelBuilder.Entity(clrType).Property("Id").ValueGeneratedNever();

                // *** GLOBAL QUERY FILTER (SOFT DELETE) ***
                // IsDeleted == true görülmek istendiği zaman: IgnoreQueryFilters([QueryFilters.SoftDelete])
                if (typeof(ISoftDeletableEntity).IsAssignableFrom(clrType))
                {
                    var parameter = Expression.Parameter(clrType, "e");
                    var isDeleted = Expression.Call(typeof(EF), nameof(EF.Property), new[] { typeof(bool) }, parameter, Expression.Constant("IsDeleted"));
                    var lambda = Expression.Lambda(Expression.Equal(isDeleted, Expression.Constant(false)), parameter);
                    modelBuilder.Entity(clrType).HasQueryFilter(QueryFilters.SoftDelete, lambda);
                }

                // *** GLOBAL QUERY FILTER (TENANT) ***
                // Her kullanıcı sadece kendi şirketinin verisini görür. Oturum yoksa hiçbir kayıt dönmez.
                if (typeof(ITenantEntity).IsAssignableFrom(clrType))
                {
                    var parameter = Expression.Parameter(clrType, "e");
                    var companyId = Expression.Convert(
                        Expression.Call(typeof(EF), nameof(EF.Property), new[] { typeof(Guid) }, parameter, Expression.Constant("CompanyId")),
                        typeof(Guid?));
                    var current = Expression.Property(Expression.Constant(this), nameof(CurrentCompanyId));
                    var lambda = Expression.Lambda(Expression.Equal(companyId, current), parameter);
                    modelBuilder.Entity(clrType).HasQueryFilter(QueryFilters.Tenant, lambda);
                }
            }
        }

        private async Task PublishDomainEventsAsync(CancellationToken cancellationToken)
        {
            // Event handler'lar yeni entity ekleyip yeni event üretebilir (örn. Alert -> AlertRaised),
            // bu yüzden yayınlanacak event kalmayana kadar döngü devam eder.
            for (var round = 0; round < 10; round++)
            {
                var domainEntities = ChangeTracker
                    .Entries<Entity>()
                    .Select(entry => entry.Entity)
                    .Where(entity => entity.DomainEvents.Any())
                    .ToList();

                if (domainEntities.Count == 0) return;

                var domainEvents = domainEntities.SelectMany(entity => entity.DomainEvents).ToList();

                // Event'leri temizle ki tekrar fırlatılmasın
                domainEntities.ForEach(entity => entity.ClearDomainEvents());

                foreach (var domainEvent in domainEvents)
                {
                    await _publisher.Publish(domainEvent, cancellationToken);
                }
            }
        }
    }
}

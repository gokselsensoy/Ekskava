using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class DriverConfiguration : IEntityTypeConfiguration<Driver>
    {
        public void Configure(EntityTypeBuilder<Driver> builder)
        {
            builder.ToTable("Drivers");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.FullName).IsRequired().HasMaxLength(150);
            builder.Property(x => x.PhoneNumber).HasMaxLength(20);
            builder.Property(x => x.SubcontractorName).HasMaxLength(200);
            builder.Property(x => x.LicenseInfo).HasMaxLength(200);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.HasIndex(x => x.CompanyId);
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);

            // Ücret geçmişi: Driver aggregate'inin parçası
            builder.HasMany(x => x.Rates).WithOne().HasForeignKey(r => r.DriverId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(x => x.Rates).UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }

    public class DriverRateConfiguration : IEntityTypeConfiguration<DriverRate>
    {
        public void Configure(EntityTypeBuilder<DriverRate> builder)
        {
            builder.ToTable("DriverRates");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OvertimeHourlyRate).HasPrecision(18, 2);
            builder.Property(x => x.StandardDailyHours).HasPrecision(4, 2);
            builder.HasIndex(x => new { x.DriverId, x.EffectiveFrom }).IsUnique();
        }
    }

    public class DriverPaymentConfiguration : IEntityTypeConfiguration<DriverPayment>
    {
        public void Configure(EntityTypeBuilder<DriverPayment> builder)
        {
            builder.ToTable("DriverPayments");
            builder.HasKey(x => x.Id);
            builder.Ignore(x => x.SignedAmountAgainstBalance);
            builder.Property(x => x.Description).HasMaxLength(500);
            builder.HasIndex(x => new { x.CompanyId, x.Date });
            builder.HasIndex(x => new { x.DriverId, x.Date });
            builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            // Eşzamanlılık belirteci: aynı kayıt aynı anda iki ödemeye bağlanamaz.
            builder.Property(x => x.SettlementId).IsConcurrencyToken();
            builder.HasOne<DriverSettlement>().WithMany().HasForeignKey(x => x.SettlementId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class DriverSettlementConfiguration : IEntityTypeConfiguration<DriverSettlement>
    {
        public void Configure(EntityTypeBuilder<DriverSettlement> builder)
        {
            builder.ToTable("DriverSettlements");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ExtraReason).HasMaxLength(300);
            builder.Property(x => x.Note).HasMaxLength(500);
            builder.HasIndex(x => new { x.CompanyId, x.PaidDate });
            builder.HasIndex(x => new { x.DriverId, x.PeriodTo });
            builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}

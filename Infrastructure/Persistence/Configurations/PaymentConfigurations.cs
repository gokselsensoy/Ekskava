using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class WorkLogPaymentConfiguration : IEntityTypeConfiguration<WorkLogPayment>
    {
        public void Configure(EntityTypeBuilder<WorkLogPayment> builder)
        {
            builder.ToTable("WorkLogPayments");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.DriverPaymentId, x.WorkLogId }).IsUnique();
            builder.HasIndex(x => x.WorkLogId);
            builder.HasOne<DriverPayment>().WithMany(p => p.Allocations).HasForeignKey(x => x.DriverPaymentId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne<WorkLog>().WithMany().HasForeignKey(x => x.WorkLogId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class CustomerPaymentConfiguration : IEntityTypeConfiguration<CustomerPayment>
    {
        public void Configure(EntityTypeBuilder<CustomerPayment> builder)
        {
            builder.ToTable("CustomerPayments");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.CompanyId, x.Date });
            builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class FuelPriceConfiguration : IEntityTypeConfiguration<FuelPrice>
    {
        public void Configure(EntityTypeBuilder<FuelPrice> builder)
        {
            builder.ToTable("FuelPrices");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Diesel).HasPrecision(12, 3);
            builder.Property(x => x.Gasoline).HasPrecision(12, 3);
            builder.HasIndex(x => new { x.ProvinceCode, x.Date }).IsUnique();
        }
    }
}

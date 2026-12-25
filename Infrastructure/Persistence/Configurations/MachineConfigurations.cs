using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class MachineConfiguration : IEntityTypeConfiguration<Machine>
    {
        public void Configure(EntityTypeBuilder<Machine> builder)
        {
            builder.ToTable("Machines");
            builder.HasKey(x => x.Id);
            builder.Ignore(x => x.NextServiceAt);
            builder.Property(x => x.BillingUnit).HasDefaultValue(BillingUnit.Hour).HasSentinel((BillingUnit)0);
            builder.Property(x => x.DefaultHourlyBillingRate).HasPrecision(18, 4);
            builder.Property(x => x.PricePerTrip).HasPrecision(18, 4);
            builder.Property(x => x.PricePerM3).HasPrecision(18, 4);
            builder.Property(x => x.PricePerKg).HasPrecision(18, 4);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
            builder.Property(x => x.PlateNumber).HasMaxLength(20);
            builder.Property(x => x.Brand).HasMaxLength(100);
            builder.Property(x => x.Model).HasMaxLength(100);
            builder.Property(x => x.SerialNumber).HasMaxLength(100);
            builder.Property(x => x.RentalSupplier).HasMaxLength(200);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.Property(x => x.CurrentMeterReading).HasPrecision(12, 1);
            builder.Property(x => x.ServiceInterval).HasPrecision(12, 1);
            builder.Property(x => x.LastServiceMeterReading).HasPrecision(12, 1);
            builder.HasIndex(x => x.CompanyId);
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
    {
        public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
        {
            builder.ToTable("MaintenanceRecords");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.MeterReading).HasPrecision(12, 1);
            builder.Property(x => x.PerformedBy).HasMaxLength(200);
            builder.Property(x => x.Description).HasMaxLength(1000);
            builder.HasIndex(x => new { x.MachineId, x.Date });
            builder.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.ContactName).HasMaxLength(150);
            builder.Property(x => x.TaxNumber).HasMaxLength(20);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.HasIndex(x => x.CompanyId);
        }
    }

    public class SiteConfiguration : IEntityTypeConfiguration<Site>
    {
        public void Configure(EntityTypeBuilder<Site> builder)
        {
            builder.ToTable("Sites");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.DumpSite).HasMaxLength(200);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.HasIndex(x => x.CompanyId);
            builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
        }
    }
}

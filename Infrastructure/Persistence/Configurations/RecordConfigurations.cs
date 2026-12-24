using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace Infrastructure.Persistence.Configurations
{
    public class WorkLogConfiguration : IEntityTypeConfiguration<WorkLog>
    {
        public void Configure(EntityTypeBuilder<WorkLog> builder)
        {
            builder.ToTable("WorkLogs");
            builder.HasKey(x => x.Id);
            builder.Ignore(x => x.MeterDifference);
            builder.Property(x => x.WorkedHours).HasPrecision(5, 2);
            builder.Property(x => x.ReportedWorkedHours).HasPrecision(5, 2);
            builder.Property(x => x.RegularHours).HasPrecision(5, 2);
            builder.Property(x => x.OvertimeHours).HasPrecision(5, 2);
            builder.Property(x => x.MeterStart).HasPrecision(12, 1);
            builder.Property(x => x.MeterEnd).HasPrecision(12, 1);
            builder.Property(x => x.VolumeM3).HasPrecision(12, 2);
            builder.Property(x => x.WeightKg).HasPrecision(14, 2);
            builder.Ignore(x => x.RemainingCost);
            builder.Ignore(x => x.BillingQuantity);
            // Eski kayıtların tamamı saatlik faturalanmıştı.
            builder.Property(x => x.BillingUnit).HasDefaultValue(BillingUnit.Hour).HasSentinel((BillingUnit)0);
            builder.Property(x => x.BillingHourlyRate).HasPrecision(18, 4); // kg fiyatı kuruşun altında olabilir
            builder.Property(x => x.DieselPrice).HasPrecision(12, 3);
            // Eşzamanlılık belirteci: aynı puantaja aynı anda iki ödeme fazladan yazılamaz.
            builder.Property(x => x.PaidAmount).IsConcurrencyToken();
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.Property(x => x.ExternalMachine).HasMaxLength(150);

            // Ücret snapshot'ı (Value Object) aynı tabloda kolon olarak tutulur.
            builder.OwnsOne(x => x.Pay, p =>
            {
                p.Property(v => v.PayType).HasColumnName("PayType");
                p.Property(v => v.Rate).HasColumnName("PayRate").HasPrecision(18, 2);
                p.Property(v => v.OvertimeHourlyRate).HasColumnName("PayOvertimeHourlyRate").HasPrecision(18, 2);
                p.Property(v => v.StandardDailyHours).HasColumnName("PayStandardDailyHours").HasPrecision(5, 2);
                p.Property(v => v.OvertimeMultiplier).HasColumnName("PayOvertimeMultiplier").HasPrecision(5, 2);
            });
            builder.Navigation(x => x.Pay).IsRequired();

            builder.HasIndex(x => new { x.CompanyId, x.WorkDate });
            builder.HasIndex(x => new { x.DriverId, x.WorkDate });
            builder.HasIndex(x => new { x.MachineId, x.WorkDate });
            builder.HasIndex(x => new { x.SiteId, x.WorkDate });
            builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
            // Eşzamanlılık belirteci: aynı kayıt aynı anda iki ödemeye bağlanamaz.
            builder.Property(x => x.SettlementId).IsConcurrencyToken();
            builder.HasOne<DriverSettlement>().WithMany().HasForeignKey(x => x.SettlementId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class FuelEntryConfiguration : IEntityTypeConfiguration<FuelEntry>
    {
        public void Configure(EntityTypeBuilder<FuelEntry> builder)
        {
            builder.ToTable("FuelEntries");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Liters).HasPrecision(10, 2);
            builder.Property(x => x.ReportedLiters).HasPrecision(10, 2);
            builder.Property(x => x.UnitPrice).HasPrecision(12, 3);
            builder.Property(x => x.MeterReading).HasPrecision(12, 1);
            builder.Property(x => x.Station).HasMaxLength(150);
            builder.Property(x => x.ReceiptNumber).HasMaxLength(50);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.HasIndex(x => new { x.CompanyId, x.Date });
            builder.HasIndex(x => new { x.MachineId, x.Date });
            builder.HasIndex(x => new { x.DriverId, x.Date });
            builder.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
            // Eşzamanlılık belirteci: aynı kayıt aynı anda iki ödemeye bağlanamaz.
            builder.Property(x => x.SettlementId).IsConcurrencyToken();
            builder.HasOne<DriverSettlement>().WithMany().HasForeignKey(x => x.SettlementId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
    {
        public void Configure(EntityTypeBuilder<Expense> builder)
        {
            builder.ToTable("Expenses");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Description).HasMaxLength(1000);
            builder.HasIndex(x => new { x.CompanyId, x.Date });
            builder.HasIndex(x => new { x.DriverId, x.Date });
            builder.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
            // Eşzamanlılık belirteci: aynı kayıt aynı anda iki ödemeye bağlanamaz.
            builder.Property(x => x.SettlementId).IsConcurrencyToken();
            builder.HasOne<DriverSettlement>().WithMany().HasForeignKey(x => x.SettlementId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class AlertRuleConfiguration : IEntityTypeConfiguration<AlertRule>
    {
        public void Configure(EntityTypeBuilder<AlertRule> builder)
        {
            builder.ToTable("AlertRules");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.HasIndex(x => x.CompanyId);
        }
    }

    public class AlertConfiguration : IEntityTypeConfiguration<Alert>
    {
        public void Configure(EntityTypeBuilder<Alert> builder)
        {
            builder.ToTable("Alerts");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Message).IsRequired().HasMaxLength(1000);
            builder.Property(x => x.ResolutionNote).HasMaxLength(500);
            builder.HasIndex(x => new { x.CompanyId, x.Status, x.CreatedAt });
            builder.HasIndex(x => x.RecordId);
        }
    }

    public class RecordRevisionConfiguration : IEntityTypeConfiguration<RecordRevision>
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public void Configure(EntityTypeBuilder<RecordRevision> builder)
        {
            builder.ToTable("RecordRevisions");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);

            // Değişiklik listesi PostgreSQL jsonb kolonunda saklanır.
            builder.Property(x => x.Changes)
                .HasColumnType("jsonb")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, JsonOptions),
                    v => JsonSerializer.Deserialize<List<FieldChange>>(v, JsonOptions) ?? new List<FieldChange>(),
                    new ValueComparer<List<FieldChange>>(
                        (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
                        v => JsonSerializer.Serialize(v, JsonOptions).GetHashCode(),
                        v => v.ToList()));

            builder.HasIndex(x => new { x.RecordType, x.RecordId });
        }
    }
}

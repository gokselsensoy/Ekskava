using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;
using Domain.Services;
using Domain.ValueObjects;

namespace Domain.Entities
{
    /// <summary>Yakıt dışı masraflar (tamir, parça, lastik, döküm ücreti, yemek...).</summary>
    public class Expense : ApprovableRecord, IAggregateRoot
    {
        public Guid? DriverId { get; private set; }
        public DateOnly Date { get; private set; }
        public ExpenseCategory Category { get; private set; }
        public decimal Amount { get; private set; }
        public decimal ReportedAmount { get; private set; }
        public Guid? MachineId { get; private set; }
        public Guid? SiteId { get; private set; }
        public PaymentMethod PaymentMethod { get; private set; }
        public string? Description { get; private set; }

        protected override RecordType RecordType => RecordType.Expense;
        protected override Guid? OwnerDriverId => DriverId;

        private Expense() { }

        public static Expense Submit(Guid companyId, Guid? driverId, ExpenseDetails details)
        {
            var e = new Expense { Id = Guid.NewGuid(), CompanyId = companyId, DriverId = driverId };
            e.Apply(details);
            e.ReportedAmount = e.Amount;
            e.RaiseSubmitted(false);
            return e;
        }

        public void UpdateByDriver(Guid driverId, ExpenseDetails details)
        {
            EnsureDriverCanEdit(driverId);
            Apply(details);
            ReportedAmount = Amount;
            RaiseSubmitted(true);
        }

        public bool Correct(Guid? driverId, ExpenseDetails d, string reason)
        {
            EnsureNotSettled();
            var changes = new List<FieldChange>();
            FieldChangeTracker.Track(changes, "Operatör", DriverId, driverId);
            FieldChangeTracker.Track(changes, "Tarih", Date, d.Date);
            FieldChangeTracker.Track(changes, "Kategori", Category, d.Category);
            FieldChangeTracker.Track(changes, "Tutar", Amount, WorkPayCalculator.Round(d.Amount));
            FieldChangeTracker.Track(changes, "Makine", MachineId, d.MachineId);
            FieldChangeTracker.Track(changes, "Şantiye", SiteId, d.SiteId);
            FieldChangeTracker.Track(changes, "Ödeme", PaymentMethod, d.PaymentMethod);
            FieldChangeTracker.Track(changes, "Açıklama", Description, d.Description);
            DriverId = driverId;
            Apply(d);
            return RaiseCorrected(changes, reason);
        }

        private void Apply(ExpenseDetails d)
        {
            if (d.Amount <= 0) throw new BusinessRuleException("Tutar 0'dan büyük olmalıdır.");
            if (d.Date > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))) throw new BusinessRuleException("İleri tarihli masraf girilemez.");
            Date = d.Date;
            Category = d.Category;
            Amount = WorkPayCalculator.Round(d.Amount);
            MachineId = d.MachineId;
            SiteId = d.SiteId;
            PaymentMethod = d.PaymentMethod;
            Description = string.IsNullOrWhiteSpace(d.Description) ? null : d.Description.Trim();
        }
    }
}

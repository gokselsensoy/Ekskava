using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;
using Domain.Services;
using Domain.ValueObjects;

namespace Domain.Entities
{
    /// <summary>Yakıt alımı (motorin / benzin / AdBlue).</summary>
    public class FuelEntry : ApprovableRecord, IAggregateRoot
    {
        public Guid? DriverId { get; private set; }
        public Guid MachineId { get; private set; }
        public Guid? SiteId { get; private set; }
        public DateOnly Date { get; private set; }
        public FuelType FuelType { get; private set; }
        public decimal Liters { get; private set; }
        public decimal UnitPrice { get; private set; }
        public decimal TotalAmount { get; private set; }
        public decimal ReportedLiters { get; private set; }
        public decimal ReportedTotalAmount { get; private set; }
        public decimal? MeterReading { get; private set; }
        public string? Station { get; private set; }
        public PaymentMethod PaymentMethod { get; private set; }
        /// <summary>Fiş / fatura numarası.</summary>
        public string? ReceiptNumber { get; private set; }
        public string? Notes { get; private set; }

        protected override RecordType RecordType => RecordType.FuelEntry;
        protected override Guid? OwnerDriverId => DriverId;

        private FuelEntry() { }

        public static FuelEntry Submit(Guid companyId, Guid? driverId, FuelEntryDetails details)
        {
            var entry = new FuelEntry { Id = Guid.NewGuid(), CompanyId = companyId, DriverId = driverId };
            entry.Apply(details);
            entry.ReportedLiters = entry.Liters;
            entry.ReportedTotalAmount = entry.TotalAmount;
            entry.RaiseSubmitted(false);
            return entry;
        }

        public void UpdateByDriver(Guid driverId, FuelEntryDetails details)
        {
            EnsureDriverCanEdit(driverId);
            Apply(details);
            ReportedLiters = Liters;
            ReportedTotalAmount = TotalAmount;
            RaiseSubmitted(true);
        }

        public bool Correct(Guid? driverId, FuelEntryDetails d, string reason)
        {
            EnsureNotSettled();
            var changes = new List<FieldChange>();
            FieldChangeTracker.Track(changes, "Operatör", DriverId, driverId);
            FieldChangeTracker.Track(changes, "Makine", MachineId, d.MachineId);
            FieldChangeTracker.Track(changes, "Şantiye", SiteId, d.SiteId);
            FieldChangeTracker.Track(changes, "Tarih", Date, d.Date);
            FieldChangeTracker.Track(changes, "Yakıt tipi", FuelType, d.FuelType);
            FieldChangeTracker.Track(changes, "Sayaç", MeterReading, d.MeterReading);
            FieldChangeTracker.Track(changes, "İstasyon", Station, d.Station);
            FieldChangeTracker.Track(changes, "Ödeme", PaymentMethod, d.PaymentMethod);
            FieldChangeTracker.Track(changes, "Fiş no", ReceiptNumber, d.ReceiptNumber);
            FieldChangeTracker.Track(changes, "Not", Notes, d.Notes);
            var (oldLiters, oldPrice, oldTotal) = (Liters, UnitPrice, TotalAmount);

            DriverId = driverId;
            Apply(d);
            FieldChangeTracker.Track(changes, "Litre", oldLiters, Liters);
            FieldChangeTracker.Track(changes, "Birim fiyat", oldPrice, UnitPrice);
            FieldChangeTracker.Track(changes, "Tutar", oldTotal, TotalAmount);
            return RaiseCorrected(changes, reason);
        }

        private void Apply(FuelEntryDetails d)
        {
            if (d.MachineId == Guid.Empty) throw new BusinessRuleException("Makine seçilmelidir.");
            if (d.Liters <= 0 || d.Liters > 5000) throw new BusinessRuleException("Litre 0 ile 5000 arasında olmalıdır.");
            if (d.UnitPrice is null && d.TotalAmount is null) throw new BusinessRuleException("Birim fiyat veya toplam tutar girilmelidir.");
            if (d.UnitPrice is <= 0 || d.TotalAmount is <= 0) throw new BusinessRuleException("Fiyat 0'dan büyük olmalıdır.");
            if (d.Date > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))) throw new BusinessRuleException("İleri tarihli yakıt girilemez.");

            // Tutar girildiyse esas alınır (fişteki rakam), birim fiyat ondan türetilir.
            var total = d.TotalAmount ?? d.Liters * d.UnitPrice!.Value;
            var unit = d.TotalAmount.HasValue ? d.TotalAmount.Value / d.Liters : d.UnitPrice!.Value;

            MachineId = d.MachineId;
            SiteId = d.SiteId;
            Date = d.Date;
            FuelType = d.FuelType;
            Liters = WorkPayCalculator.Round(d.Liters);
            TotalAmount = WorkPayCalculator.Round(total);
            UnitPrice = Math.Round(unit, 3, MidpointRounding.AwayFromZero);
            MeterReading = d.MeterReading;
            Station = d.Station;
            PaymentMethod = d.PaymentMethod;
            ReceiptNumber = d.ReceiptNumber;
            Notes = string.IsNullOrWhiteSpace(d.Notes) ? null : d.Notes.Trim();
        }
    }
}

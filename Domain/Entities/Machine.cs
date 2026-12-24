using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>İş makinesi veya kamyon.</summary>
    public class Machine : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public string Name { get; private set; } = default!;
        public MachineType Type { get; private set; }
        public string? PlateNumber { get; private set; }
        public string? Brand { get; private set; }
        public string? Model { get; private set; }
        public int? Year { get; private set; }
        public string? SerialNumber { get; private set; }

        public MachineOwnership Ownership { get; private set; }
        public string? RentalSupplier { get; private set; }
        /// <summary>Kiralık makine için saatlik kira maliyeti.</summary>
        public decimal? RentalCostPerHour { get; private set; }
        /// <summary>Müşteriye hangi birimden fatura edilir (saat; kamyonda sefer / m³ / kg).</summary>
        public BillingUnit BillingUnit { get; private set; }
        /// <summary>Müşteriye varsayılan BİRİM fiyat; birim <see cref="BillingUnit"/> ile belirlenir (puantaja snapshot olarak yazılır).</summary>
        public decimal? DefaultHourlyBillingRate { get; private set; }

        public MeterType MeterType { get; private set; }
        public decimal CurrentMeterReading { get; private set; }
        /// <summary>Kaç saatte / km'de bir bakım yapılır (örn. 250 saat).</summary>
        public decimal? ServiceInterval { get; private set; }
        public decimal? LastServiceMeterReading { get; private set; }
        public DateOnly? InspectionExpiryDate { get; private set; }
        public DateOnly? InsuranceExpiryDate { get; private set; }
        public string? Notes { get; private set; }

        public decimal? NextServiceAt => ServiceInterval.HasValue ? (LastServiceMeterReading ?? 0) + ServiceInterval.Value : null;

        private Machine() { }

        public static Machine Create(Guid companyId, string name, MachineType type, MeterType meterType, decimal initialMeterReading)
        {
            if (initialMeterReading < 0) throw new BusinessRuleException("Sayaç değeri negatif olamaz.");
            var machine = new Machine
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                MeterType = meterType,
                CurrentMeterReading = initialMeterReading,
                BillingUnit = BillingUnit.Hour,
                Ownership = MachineOwnership.Owned
            };
            machine.Rename(name, type);
            return machine;
        }

        public void Rename(string name, MachineType type)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new BusinessRuleException("Makine adı boş olamaz.");
            Name = name.Trim();
            Type = type;
        }

        public void UpdateDetails(string? plateNumber, string? brand, string? model, int? year, string? serialNumber, DateOnly? inspectionExpiry, DateOnly? insuranceExpiry, string? notes)
        {
            PlateNumber = plateNumber?.Trim().ToUpperInvariant();
            Brand = brand;
            Model = model;
            Year = year;
            SerialNumber = serialNumber;
            InspectionExpiryDate = inspectionExpiry;
            InsuranceExpiryDate = insuranceExpiry;
            Notes = notes;
        }

        public void SetOwnership(MachineOwnership ownership, string? rentalSupplier, decimal? rentalCostPerHour)
        {
            if (rentalCostPerHour is < 0) throw new BusinessRuleException("Kira bedeli negatif olamaz.");
            Ownership = ownership;
            RentalSupplier = ownership == MachineOwnership.Rented ? rentalSupplier : null;
            RentalCostPerHour = ownership == MachineOwnership.Rented ? rentalCostPerHour : null;
        }

        public void SetBilling(BillingUnit unit, decimal? unitPrice)
        {
            if (unitPrice is < 0) throw new BusinessRuleException("Fatura ücreti negatif olamaz.");
            if (Type == MachineType.DumpTruck && unit == BillingUnit.Hour)
                throw new BusinessRuleException("Kamyon için sefer, metreküp veya kilogram seçin.");
            if (Type != MachineType.DumpTruck && unit != BillingUnit.Hour)
                throw new BusinessRuleException("Sefer, metreküp ve kilogram yalnızca kamyonlar için seçilebilir.");
            BillingUnit = unit;
            DefaultHourlyBillingRate = unitPrice;
        }

        public void ConfigureService(decimal? serviceInterval, decimal? lastServiceMeterReading)
        {
            if (serviceInterval is <= 0) throw new BusinessRuleException("Bakım aralığı 0'dan büyük olmalıdır.");
            ServiceInterval = serviceInterval;
            LastServiceMeterReading = lastServiceMeterReading;
        }

        /// <summary>
        /// Puantaj veya yakıt girişinden gelen sayaç değerini işler.
        /// Geriye giden sayaç güncellenmez; false döner (şüpheli durum uyarısı için).
        /// </summary>
        public bool TryAdvanceMeter(decimal reading)
        {
            if (reading < CurrentMeterReading) return false;
            CurrentMeterReading = reading;
            return true;
        }

        /// <summary>Sahibinin sayacı elle düzeltmesi (sayaç değişimi vb.).</summary>
        public void SetMeterReading(decimal reading)
        {
            if (reading < 0) throw new BusinessRuleException("Sayaç değeri negatif olamaz.");
            CurrentMeterReading = reading;
        }

        public void RecordService(decimal meterReading)
        {
            LastServiceMeterReading = meterReading;
            TryAdvanceMeter(meterReading);
        }

        public bool IsServiceDue(int warningMargin) =>
            NextServiceAt.HasValue && CurrentMeterReading >= NextServiceAt.Value - warningMargin;
    }
}

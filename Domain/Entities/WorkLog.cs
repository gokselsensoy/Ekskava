using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;
using Domain.Services;
using Domain.ValueObjects;

namespace Domain.Entities
{
    /// <summary>
    /// Günlük puantaj: bir operatörün bir gün, bir makinede, bir şantiyede yaptığı çalışma.
    /// </summary>
    public class WorkLog : ApprovableRecord, IAggregateRoot
    {
        public Guid DriverId { get; private set; }
        public Guid? MachineId { get; private set; }
        /// <summary>Dışarıdan operatörün kendi makinesiyle çalıştığı durumda makinenin tanımı (marka/model, plaka).</summary>
        public string? ExternalMachine { get; private set; }
        public Guid? SiteId { get; private set; }
        public DateOnly WorkDate { get; private set; }
        public TimeOnly? StartTime { get; private set; }
        public TimeOnly? EndTime { get; private set; }
        public int BreakMinutes { get; private set; }
        public decimal WorkedHours { get; private set; }
        /// <summary>Operatörün ilk beyan ettiği saat. Düzeltmelerden etkilenmez (beyan/gerçek karşılaştırması için).</summary>
        public decimal ReportedWorkedHours { get; private set; }
        public decimal? MeterStart { get; private set; }
        public decimal? MeterEnd { get; private set; }
        /// <summary>Kamyon sefer sayısı / kepçenin yüklediği kamyon sayısı.</summary>
        public int? TripCount { get; private set; }
        public decimal? VolumeM3 { get; private set; }
        /// <summary>Taşınan yük (kg).</summary>
        public decimal? WeightKg { get; private set; }
        public string? Notes { get; private set; }

        public PaySnapshot Pay { get; private set; } = default!;
        /// <summary>Ücret bu kayıt için elle belirlendi mi? Geriye dönük ücret uygulaması bu kayda dokunmaz.</summary>
        public bool IsPayManual { get; private set; }
        public decimal RegularHours { get; private set; }
        public decimal OvertimeHours { get; private set; }
        /// <summary>Operatöre bu gün için hesaplanan ücret (aylık maaş hariç).</summary>
        public decimal DriverCost { get; private set; }
        /// <summary>Müşteriye hangi birimden fatura edildi (makineden/şantiyeden snapshot).</summary>
        public BillingUnit BillingUnit { get; private set; } = BillingUnit.Hour;
        /// <summary>Müşteriye BİRİM fiyat (saat / sefer / m³ / kg başına; snapshot).</summary>
        public decimal? BillingHourlyRate { get; private set; }
        public decimal BillingAmount { get; private set; }
        /// <summary>Doluysa BillingAmount elle girilmiştir (özel tutar); burada birim fiyata göre çıkan tutar durur.</summary>
        public decimal? NormalBillingAmount { get; private set; }
        /// <summary>Doluysa DriverCost elle girilmiştir (özel tutar); burada tarifeye göre çıkan ücret durur.</summary>
        public decimal? NormalDriverCost { get; private set; }
        /// <summary>Operatöre bu puantaja bağlanarak ödenen tutar (hesap kapatma dışındaki ödemeler).</summary>
        public decimal PaidAmount { get; private set; }
        /// <summary>Çalışma günündeki motorin pompa fiyatı (TL/lt); müşteri dökümünde gösterilir.</summary>
        public decimal? DieselPrice { get; private set; }

        /// <summary>Operatöre bu puantaj için ödenecek kalan (hesap kapatma hariç).</summary>
        public decimal RemainingCost => DriverCost - PaidAmount;
        public decimal BillingQuantity => BillingUnit switch
        {
            BillingUnit.Trip => TripCount ?? 0,
            BillingUnit.CubicMeter => VolumeM3 ?? 0,
            BillingUnit.Kilogram => WeightKg ?? 0,
            _ => WorkedHours
        };

        public decimal? MeterDifference => MeterStart.HasValue && MeterEnd.HasValue ? MeterEnd - MeterStart : null;

        protected override RecordType RecordType => RecordType.WorkLog;
        protected override Guid? OwnerDriverId => DriverId;

        private WorkLog() { }

        public static WorkLog Submit(Guid companyId, Guid driverId, WorkLogDetails details, PaySnapshot pay, BillingTerms billing, CustomAmounts? custom = null)
        {
            if (driverId == Guid.Empty) throw new BusinessRuleException("Operatör seçilmelidir.");
            var log = new WorkLog { Id = Guid.NewGuid(), CompanyId = companyId, DriverId = driverId };
            log.Pay = pay;
            log.SetBilling(billing);
            log.Apply(details);
            log.ReportedWorkedHours = log.WorkedHours;
            log.Recalculate();
            if (custom is not null) log.SetCustomAmounts(custom);
            log.RaiseSubmitted(isUpdate: false);
            return log;
        }

        /// <summary>Operatörün henüz onaylanmamış kendi kaydını güncellemesi.</summary>
        /// <param name="billing">Makine veya şantiye değiştiyse yeni fatura koşulu; değişmediyse null (kayıt anındaki korunur).</param>
        public void UpdateByDriver(Guid driverId, WorkLogDetails details, BillingTerms? billing = null)
        {
            EnsureDriverCanEdit(driverId);
            EnsureNoPayment();
            if (billing is not null) SetBilling(billing);
            Apply(details);
            ReportedWorkedHours = WorkedHours;
            Recalculate();
            RaiseSubmitted(isUpdate: true);
        }

        /// <summary>
        /// Sahibi/yöneticinin düzeltmesi. Ücret/fatura ücreti sadece açıkça verilirse değişir;
        /// verilmezse kayıt anındaki snapshot korunur.
        /// </summary>
        /// <param name="custom">Özel tutarlar; null ise kayıttaki korunur, <see cref="CustomAmounts.None"/> ise kaldırılır.</param>
        public bool Correct(Guid driverId, WorkLogDetails details, PaySnapshot? payOverride, BillingTerms? billingOverride, string reason, bool payIsManual = false, decimal? dieselPrice = null, CustomAmounts? custom = null)
        {
            EnsureNotSettled();
            if (PaidAmount > 0 && driverId != DriverId)
                throw new BusinessRuleException("Bu puantaja ödeme yapıldı, operatörü değiştirilemez. Önce ödemeyi silin.");
            var changes = new List<FieldChange>();
            FieldChangeTracker.Track(changes, "Operatör", DriverId, driverId);
            FieldChangeTracker.Track(changes, "Makine", MachineId, details.MachineId);
            FieldChangeTracker.Track(changes, "Dış makine", ExternalMachine, string.IsNullOrWhiteSpace(details.ExternalMachine) ? null : details.ExternalMachine.Trim());
            FieldChangeTracker.Track(changes, "Şantiye", SiteId, details.SiteId);
            FieldChangeTracker.Track(changes, "Tarih", WorkDate, details.WorkDate);
            FieldChangeTracker.Track(changes, "Başlangıç", StartTime, details.StartTime);
            FieldChangeTracker.Track(changes, "Bitiş", EndTime, details.EndTime);
            FieldChangeTracker.Track(changes, "Mola (dk)", BreakMinutes, details.BreakMinutes);
            FieldChangeTracker.Track(changes, "Saatmetre başlangıç", MeterStart, details.MeterStart);
            FieldChangeTracker.Track(changes, "Saatmetre bitiş", MeterEnd, details.MeterEnd);
            FieldChangeTracker.Track(changes, "Sefer", TripCount, details.TripCount);
            FieldChangeTracker.Track(changes, "Hacim (m³)", VolumeM3, details.VolumeM3);
            FieldChangeTracker.Track(changes, "Ağırlık (kg)", WeightKg, details.WeightKg);
            FieldChangeTracker.Track(changes, "Not", Notes, details.Notes);

            var oldHours = WorkedHours;
            var oldCost = DriverCost;
            var oldBilling = BillingAmount;
            var (oldCustomCost, oldCustomBilling) = (CustomDriverCost, CustomBillingAmount);

            if (billingOverride is not null)
            {
                FieldChangeTracker.Track(changes, "Fatura birimi", BillingUnit, billingOverride.Unit);
                FieldChangeTracker.Track(changes, "Fatura birim fiyatı", BillingHourlyRate, billingOverride.UnitPrice);
                SetBilling(billingOverride);
            }

            if (payOverride is not null && payOverride != Pay)
            {
                FieldChangeTracker.Track(changes, "Ücret", $"{Pay.PayType} {Pay.Rate:0.##}", $"{payOverride.PayType} {payOverride.Rate:0.##}");
                Pay = payOverride;
            }
            if (payOverride is not null) IsPayManual = payIsManual;

            DriverId = driverId;
            Apply(details); // ücret ve fatura koşullarından sonra: zorunlu alanlar onlara göre belirlenir
            FieldChangeTracker.Track(changes, "Çalışma saati", oldHours, WorkedHours);
            if (dieselPrice.HasValue)
            {
                FieldChangeTracker.Track(changes, "Mazot fiyatı", DieselPrice, dieselPrice);
                SetDieselPrice(dieselPrice.Value);
            }

            Recalculate();
            if (custom is not null) SetCustomAmounts(custom);
            FieldChangeTracker.Track(changes, "Operatör özel tutarı", oldCustomCost, CustomDriverCost);
            FieldChangeTracker.Track(changes, "Fatura özel tutarı", oldCustomBilling, CustomBillingAmount);
            FieldChangeTracker.Track(changes, "Operatör ücreti", oldCost, DriverCost);
            FieldChangeTracker.Track(changes, "Fatura tutarı", oldBilling, BillingAmount);
            if (DriverCost < PaidAmount)
                throw new BusinessRuleException($"Bu puantaja {PaidAmount:0.00} TL ödeme yapıldı; operatör ücreti bunun altına düşemez. Önce ödemeyi silin veya tutarını azaltın.");

            return RaiseCorrected(changes, reason);
        }

        /// <summary>Geriye dönük ücret tanımında sahibinin isteğiyle ücret snapshot'ını yeniler.</summary>
        public bool ReapplyPay(PaySnapshot pay, string reason)
        {
            if (SettlementId.HasValue || PaidAmount > 0 || IsPayManual || pay == Pay) return false;
            var changes = new List<FieldChange>();
            var oldCost = DriverCost;
            FieldChangeTracker.Track(changes, "Ücret", $"{Pay.PayType} {Pay.Rate:0.##}", $"{pay.PayType} {pay.Rate:0.##}");
            Pay = pay;
            Recalculate();
            FieldChangeTracker.Track(changes, "Operatör ücreti", oldCost, DriverCost);
            return RaiseCorrected(changes, reason);
        }

        private void Apply(WorkLogDetails d)
        {
            if (d.WorkDate > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))) throw new BusinessRuleException("İleri tarihli puantaj girilemez.");
            if (d.BreakMinutes < 0 || d.BreakMinutes > 600) throw new BusinessRuleException("Mola süresi geçersiz.");
            if (d.TripCount is < 0) throw new BusinessRuleException("Sefer sayısı negatif olamaz.");
            if (d.VolumeM3 is < 0) throw new BusinessRuleException("Hacim negatif olamaz.");
            if (d.WeightKg is < 0) throw new BusinessRuleException("Ağırlık negatif olamaz.");
            if (d.MeterStart is < 0 || d.MeterEnd is < 0) throw new BusinessRuleException("Sayaç değeri negatif olamaz.");
            if (d.MeterStart.HasValue && d.MeterEnd.HasValue && d.MeterEnd < d.MeterStart)
                throw new BusinessRuleException("Saatmetre bitiş değeri başlangıçtan küçük olamaz.");

            decimal hours;
            if (d.StartTime.HasValue && d.EndTime.HasValue)
            {
                var span = d.EndTime.Value - d.StartTime.Value; // TimeOnly farkı gece yarısını otomatik sarar
                hours = (decimal)span.TotalMinutes / 60m - d.BreakMinutes / 60m;
            }
            else if (d.WorkedHours.HasValue)
            {
                hours = d.WorkedHours.Value;
            }
            else if (BillingUnit != BillingUnit.Hour)
            {
                hours = 0; // sefer / m³ / kg ile çalışan kamyonda saat isteğe bağlıdır
            }
            else
            {
                throw new BusinessRuleException("Çalışma saati veya başlangıç/bitiş saati girilmelidir.");
            }

            hours = WorkPayCalculator.Round(hours);
            var hoursOptional = BillingUnit != BillingUnit.Hour && !d.StartTime.HasValue;
            if (hours < 0 || (hours == 0 && !hoursOptional) || hours > 24) throw new BusinessRuleException("Çalışma saati 0 ile 24 arasında olmalıdır.");
            if (hours == 0 && Pay.PayType == PayType.Hourly)
                throw new BusinessRuleException("Bu operatör saatlik ücret alıyor; çalıştığı saati de girin.");
            var missing = BillingUnit switch
            {
                BillingUnit.Trip when d.TripCount is not > 0 => "Sefer sayısını girin.",
                BillingUnit.CubicMeter when d.VolumeM3 is not > 0 => "Taşınan metreküpü girin.",
                BillingUnit.Kilogram when d.WeightKg is not > 0 => "Taşınan yükü kilogram olarak girin.",
                _ => null
            };
            if (missing is not null) throw new BusinessRuleException(missing);

            var external = string.IsNullOrWhiteSpace(d.ExternalMachine) ? null : d.ExternalMachine.Trim();
            if (external is not null && d.MachineId.HasValue)
                throw new BusinessRuleException("Şirket makinesi ve dış makine aynı anda seçilemez.");

            MachineId = d.MachineId;
            ExternalMachine = external;
            SiteId = d.SiteId;
            if (WorkDate != d.WorkDate) DieselPrice = null; // yeni günün fiyatı yeniden alınır
            WorkDate = d.WorkDate;
            StartTime = d.StartTime;
            EndTime = d.EndTime;
            BreakMinutes = d.BreakMinutes;
            WorkedHours = hours;
            MeterStart = d.MeterStart;
            MeterEnd = d.MeterEnd;
            TripCount = d.TripCount;
            VolumeM3 = d.VolumeM3;
            WeightKg = d.WeightKg;
            Notes = string.IsNullOrWhiteSpace(d.Notes) ? null : d.Notes.Trim();
        }

        private void Recalculate()
        {
            var result = WorkPayCalculator.Calculate(WorkedHours, Pay, worked: true);
            RegularHours = result.RegularHours;
            OvertimeHours = result.OvertimeHours;
            var billing = WorkPayCalculator.Round(BillingQuantity * (BillingHourlyRate ?? 0));
            // Özel tutar girilmişse geçerli olan odur; yalnızca karşılaştırma için tutulan normal tutar yenilenir.
            if (NormalDriverCost.HasValue) NormalDriverCost = result.Cost; else DriverCost = result.Cost;
            if (NormalBillingAmount.HasValue) NormalBillingAmount = billing; else BillingAmount = billing;
        }

        private decimal? CustomDriverCost => NormalDriverCost.HasValue ? DriverCost : null;
        private decimal? CustomBillingAmount => NormalBillingAmount.HasValue ? BillingAmount : null;

        /// <summary>Recalculate'ten sonra çağrılır. Normal tutarla aynı girilen değer özel sayılmaz.</summary>
        private void SetCustomAmounts(CustomAmounts custom)
        {
            if (custom.Billing is < 0 || custom.DriverCost is < 0) throw new BusinessRuleException("Özel tutar negatif olamaz.");
            var (cost, billing) = (NormalDriverCost ?? DriverCost, NormalBillingAmount ?? BillingAmount);
            DriverCost = custom.DriverCost is { } c ? WorkPayCalculator.Round(c) : cost;
            NormalDriverCost = DriverCost != cost ? cost : null;
            BillingAmount = custom.Billing is { } b ? WorkPayCalculator.Round(b) : billing;
            NormalBillingAmount = BillingAmount != billing ? billing : null;
        }

        private void SetBilling(BillingTerms terms)
        {
            if (terms.UnitPrice is < 0) throw new BusinessRuleException("Fatura ücreti negatif olamaz.");
            BillingUnit = terms.Unit;
            BillingHourlyRate = terms.UnitPrice;
        }

        public void SetDieselPrice(decimal price)
        {
            if (price <= 0) throw new BusinessRuleException("Mazot fiyatı 0'dan büyük olmalıdır.");
            DieselPrice = Math.Round(price, 3);
        }

        /// <summary>Bu puantaj için operatöre (kısmi ya da tam) ödeme yapıldığını işler. Ödenen kayıt onaylanmış sayılır.</summary>
        public void AddPayment(decimal amount, Guid paidBy)
        {
            EnsureNotSettled();
            if (amount <= 0) throw new BusinessRuleException("Puantaja ayrılan tutar 0'dan büyük olmalıdır.");
            if (amount > RemainingCost)
                throw new BusinessRuleException($"{WorkDate:dd.MM.yyyy} puantajının kalan ücreti {RemainingCost:0.00} TL; daha fazlası ayrılamaz.");
            PaidAmount += amount;
            Approve(paidBy);
        }

        public void RemovePayment(decimal amount)
        {
            if (SettlementId.HasValue)
                throw new BusinessRuleException($"{WorkDate:dd.MM.yyyy} puantajının kalanı hesap kapatmayla ödendi. Önce Hesap kapatma sayfasından o ödemeyi geri alın.");
            PaidAmount = Math.Max(0, PaidAmount - amount);
        }

        public override void EnsureCanDelete()
        {
            base.EnsureCanDelete();
            EnsureNoPayment();
        }

        private void EnsureNoPayment()
        {
            if (PaidAmount > 0) throw new BusinessRuleException($"Bu puantaja {PaidAmount:0.00} TL ödeme yapıldı. Önce Avans ve ödemeler sayfasından ödemeyi silin.");
        }
    }
}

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
        public string? Notes { get; private set; }

        public PaySnapshot Pay { get; private set; } = default!;
        /// <summary>Ücret bu kayıt için elle belirlendi mi? Geriye dönük ücret uygulaması bu kayda dokunmaz.</summary>
        public bool IsPayManual { get; private set; }
        public decimal RegularHours { get; private set; }
        public decimal OvertimeHours { get; private set; }
        /// <summary>Operatöre bu gün için hesaplanan ücret (aylık maaş hariç).</summary>
        public decimal DriverCost { get; private set; }
        /// <summary>Müşteriye saatlik fatura ücreti (makineden snapshot).</summary>
        public decimal? BillingHourlyRate { get; private set; }
        public decimal BillingAmount { get; private set; }

        public decimal? MeterDifference => MeterStart.HasValue && MeterEnd.HasValue ? MeterEnd - MeterStart : null;

        protected override RecordType RecordType => RecordType.WorkLog;
        protected override Guid? OwnerDriverId => DriverId;

        private WorkLog() { }

        public static WorkLog Submit(Guid companyId, Guid driverId, WorkLogDetails details, PaySnapshot pay, decimal? billingHourlyRate)
        {
            if (driverId == Guid.Empty) throw new BusinessRuleException("Operatör seçilmelidir.");
            var log = new WorkLog { Id = Guid.NewGuid(), CompanyId = companyId, DriverId = driverId };
            log.Apply(details);
            log.ReportedWorkedHours = log.WorkedHours;
            log.Pay = pay;
            log.BillingHourlyRate = billingHourlyRate;
            log.Recalculate();
            log.RaiseSubmitted(isUpdate: false);
            return log;
        }

        /// <summary>Operatörün henüz onaylanmamış kendi kaydını güncellemesi.</summary>
        public void UpdateByDriver(Guid driverId, WorkLogDetails details)
        {
            EnsureDriverCanEdit(driverId);
            Apply(details);
            ReportedWorkedHours = WorkedHours;
            Recalculate();
            RaiseSubmitted(isUpdate: true);
        }

        /// <summary>
        /// Sahibi/yöneticinin düzeltmesi. Ücret/fatura ücreti sadece açıkça verilirse değişir;
        /// verilmezse kayıt anındaki snapshot korunur.
        /// </summary>
        public bool Correct(Guid driverId, WorkLogDetails details, PaySnapshot? payOverride, decimal? billingRateOverride, bool clearBillingRate, string reason, bool payIsManual = false)
        {
            EnsureNotSettled();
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
            FieldChangeTracker.Track(changes, "Not", Notes, details.Notes);

            var oldHours = WorkedHours;
            var oldCost = DriverCost;
            var oldBilling = BillingAmount;

            DriverId = driverId;
            Apply(details);
            FieldChangeTracker.Track(changes, "Çalışma saati", oldHours, WorkedHours);

            if (payOverride is not null && payOverride != Pay)
            {
                FieldChangeTracker.Track(changes, "Ücret", $"{Pay.PayType} {Pay.Rate:0.##}", $"{payOverride.PayType} {payOverride.Rate:0.##}");
                Pay = payOverride;
            }
            if (payOverride is not null) IsPayManual = payIsManual;

            var newBillingRate = clearBillingRate ? null : billingRateOverride ?? BillingHourlyRate;
            FieldChangeTracker.Track(changes, "Fatura saat ücreti", BillingHourlyRate, newBillingRate);
            BillingHourlyRate = newBillingRate;

            Recalculate();
            FieldChangeTracker.Track(changes, "Operatör ücreti", oldCost, DriverCost);
            FieldChangeTracker.Track(changes, "Fatura tutarı", oldBilling, BillingAmount);

            return RaiseCorrected(changes, reason);
        }

        /// <summary>Geriye dönük ücret tanımında sahibinin isteğiyle ücret snapshot'ını yeniler.</summary>
        public bool ReapplyPay(PaySnapshot pay, string reason)
        {
            if (SettlementId.HasValue || IsPayManual || pay == Pay) return false;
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
            else
            {
                throw new BusinessRuleException("Çalışma saati veya başlangıç/bitiş saati girilmelidir.");
            }

            hours = WorkPayCalculator.Round(hours);
            if (hours <= 0 || hours > 24) throw new BusinessRuleException("Çalışma saati 0 ile 24 arasında olmalıdır.");

            var external = string.IsNullOrWhiteSpace(d.ExternalMachine) ? null : d.ExternalMachine.Trim();
            if (external is not null && d.MachineId.HasValue)
                throw new BusinessRuleException("Şirket makinesi ve dış makine aynı anda seçilemez.");

            MachineId = d.MachineId;
            ExternalMachine = external;
            SiteId = d.SiteId;
            WorkDate = d.WorkDate;
            StartTime = d.StartTime;
            EndTime = d.EndTime;
            BreakMinutes = d.BreakMinutes;
            WorkedHours = hours;
            MeterStart = d.MeterStart;
            MeterEnd = d.MeterEnd;
            TripCount = d.TripCount;
            VolumeM3 = d.VolumeM3;
            Notes = string.IsNullOrWhiteSpace(d.Notes) ? null : d.Notes.Trim();
        }

        private void Recalculate()
        {
            var result = WorkPayCalculator.Calculate(WorkedHours, Pay);
            RegularHours = result.RegularHours;
            OvertimeHours = result.OvertimeHours;
            DriverCost = result.Cost;
            BillingAmount = WorkPayCalculator.Round(WorkedHours * (BillingHourlyRate ?? 0));
        }
    }
}

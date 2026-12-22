using Domain.Enums;
using Domain.ValueObjects;
using FluentValidation;

namespace Application.Features.FuelEntries.DTOs
{
    public abstract class FuelEntryInput
    {
        public Guid MachineId { get; set; }
        public Guid? SiteId { get; set; }
        public DateOnly Date { get; set; }
        public FuelType FuelType { get; set; } = FuelType.Diesel;
        public decimal Liters { get; set; }
        public decimal? UnitPrice { get; set; }
        /// <summary>Fişteki toplam tutar. Girilirse esas alınır.</summary>
        public decimal? TotalAmount { get; set; }
        public decimal? MeterReading { get; set; }
        public string? Station { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CompanyCard;
        public string? ReceiptNumber { get; set; }
        public string? Notes { get; set; }

        public FuelEntryDetails ToDetails() => new(MachineId, SiteId, Date, FuelType, Liters, UnitPrice, TotalAmount,
            MeterReading, Station, PaymentMethod, ReceiptNumber, Notes);
    }

    public class FuelEntryInputValidator<T> : AbstractValidator<T> where T : FuelEntryInput
    {
        public FuelEntryInputValidator()
        {
            RuleFor(x => x.MachineId).NotEmpty().WithMessage("Makine seçilmelidir.");
            RuleFor(x => x.Date).NotEmpty();
            RuleFor(x => x.FuelType).IsInEnum();
            RuleFor(x => x.PaymentMethod).IsInEnum();
            RuleFor(x => x.Liters).GreaterThan(0).LessThanOrEqualTo(5000).WithMessage("Litre 0 ile 5000 arasında olmalıdır.");
            RuleFor(x => x).Must(x => x.UnitPrice.HasValue || x.TotalAmount.HasValue)
                .WithName("TotalAmount").WithMessage("Birim fiyat veya toplam tutar girilmelidir.");
            RuleFor(x => x.UnitPrice).GreaterThan(0).When(x => x.UnitPrice.HasValue);
            RuleFor(x => x.TotalAmount).GreaterThan(0).When(x => x.TotalAmount.HasValue);
        }
    }

    public class FuelEntryDto
    {
        public Guid Id { get; set; }
        public Guid? DriverId { get; set; }
        public string? DriverName { get; set; }
        public Guid MachineId { get; set; }
        public string MachineName { get; set; } = default!;
        public Guid? SiteId { get; set; }
        public string? SiteName { get; set; }
        public DateOnly Date { get; set; }
        public string FuelType { get; set; } = default!;
        public decimal Liters { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal ReportedLiters { get; set; }
        public decimal ReportedTotalAmount { get; set; }
        public decimal? MeterReading { get; set; }
        public string? Station { get; set; }
        public string PaymentMethod { get; set; } = default!;
        public string? ReceiptNumber { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = default!;
        public bool IsCorrected { get; set; }
        /// <summary>Cepten ödendiyse operatöre iade edildi mi? Şirketin ödediği kayıtlarda null.</summary>
        public bool? IsPaid { get; set; }
        public int OpenAlertCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class FuelSummaryDto
    {
        public int Count { get; set; }
        public decimal TotalLiters { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AverageUnitPrice { get; set; }
        public decimal PaidByDriverAmount { get; set; }
        public int PendingCount { get; set; }
    }
}

using MediatR;
using FluentValidation;

namespace Application.Features.Reports.Queries.GetReportExcel
{
    public enum ReportExcelKind { Overview = 1, Payroll = 2, Driver = 3, Machines = 4, Machine = 5, Sites = 6, Statement = 7, Customers = 8 }

    public record ReportFile(string FileName, byte[] Content);

    /// <summary>Raporlar sayfasındaki her raporun ayrıntılı Excel dosyası.</summary>
    public class GetReportExcelQuery : DateRangeQuery, IRequest<ReportFile>
    {
        public ReportExcelKind Kind { get; set; }
        public Guid? DriverId { get; set; }
        public Guid? MachineId { get; set; }
        public Guid? CustomerId { get; set; }
        public Guid? SiteId { get; set; }
        public bool OnlyApproved { get; set; }
        /// <summary>Operatör ücreti müşteriye verilecek dosyada hiçbir zaman yer almaz; bu seçenek operatör adını da gizler.</summary>
        public bool HideDriverNames { get; set; }
    }

    public class GetReportExcelQueryValidator : DateRangeQueryValidator<GetReportExcelQuery>
    {
        public GetReportExcelQueryValidator()
        {
            RuleFor(x => x.Kind).IsInEnum();
            RuleFor(x => x.DriverId).NotEmpty().When(x => x.Kind == ReportExcelKind.Driver).WithMessage("Operatör seçilmelidir.");
            RuleFor(x => x.MachineId).NotEmpty().When(x => x.Kind == ReportExcelKind.Machine).WithMessage("Makine seçilmelidir.");
            RuleFor(x => x).Must(x => x.CustomerId.HasValue || x.SiteId.HasValue).When(x => x.Kind == ReportExcelKind.Statement)
                .WithName("CustomerId").WithMessage("Müşteri veya şantiye seçilmelidir.");
        }
    }
}

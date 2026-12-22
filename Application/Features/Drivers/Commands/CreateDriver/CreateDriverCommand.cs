using Application.Abstractions.Messaging;
using Application.Features.Drivers.DTOs;
using Domain.Enums;

namespace Application.Features.Drivers.Commands.CreateDriver
{
    public class CreateDriverCommand : ICommand<Guid>
    {
        public string FullName { get; set; } = default!;
        public string? PhoneNumber { get; set; }
        public EmploymentType EmploymentType { get; set; } = EmploymentType.Employee;
        public string? SubcontractorName { get; set; }
        public string? LicenseInfo { get; set; }
        public DateOnly? LicenseExpiryDate { get; set; }
        public string? Notes { get; set; }
        /// <summary>İlk ücret tanımı (opsiyonel).</summary>
        public DriverRateInput? InitialRate { get; set; }
        /// <summary>Operatör için telefonuyla giriş yapabileceği bir hesap aç.</summary>
        public bool CreateAccount { get; set; }
        public string? AccountPassword { get; set; }
    }
}

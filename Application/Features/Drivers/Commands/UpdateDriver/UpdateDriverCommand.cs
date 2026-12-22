using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Drivers.Commands.UpdateDriver
{
    public class UpdateDriverCommand : ICommand
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = default!;
        public string? PhoneNumber { get; set; }
        public EmploymentType EmploymentType { get; set; }
        public string? SubcontractorName { get; set; }
        public string? LicenseInfo { get; set; }
        public DateOnly? LicenseExpiryDate { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

namespace Application.Features.Auth.DTOs
{
    public class CurrentUserDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = default!;
        public string PhoneNumber { get; set; } = default!;
        public string? Email { get; set; }
        public string Role { get; set; } = default!;
        public Guid? DriverId { get; set; }
        public Guid CompanyId { get; set; }
        public string CompanyName { get; set; } = default!;
        public bool MustChangePassword { get; set; }
        public bool ShowEarningsToDrivers { get; set; }
    }

    public class AuthResponse
    {
        public string Token { get; set; } = default!;
        public DateTime ExpiresAt { get; set; }
        public CurrentUserDto User { get; set; } = default!;
    }
}

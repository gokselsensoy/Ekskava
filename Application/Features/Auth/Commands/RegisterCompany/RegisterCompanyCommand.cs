using Application.Abstractions.Messaging;
using Application.Features.Auth.DTOs;

namespace Application.Features.Auth.Commands.RegisterCompany
{
    /// <summary>Yeni bir hafriyat şirketi ve sahibinin hesabını oluşturur.</summary>
    public class RegisterCompanyCommand : ICommand<AuthResponse>
    {
        public string CompanyName { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string PhoneNumber { get; set; } = default!;
        public string? Email { get; set; }
        public string Password { get; set; } = default!;
    }
}

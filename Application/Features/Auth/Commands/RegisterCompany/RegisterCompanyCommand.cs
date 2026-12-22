using Application.Abstractions.Messaging;
using Application.Features.Auth.DTOs;

namespace Application.Features.Auth.Commands.RegisterCompany
{
    /// <summary>Yeni bir hafriyat şirketi ve sahibinin hesabını oluşturur.</summary>
    public class RegisterCompanyCommand : ICommand<AuthResponse>
    {
        public string CompanyName { get; set; } = default!;
        public string FullName { get; set; } = default!;
        /// <summary>Giriş için kullanılır; benzersizdir.</summary>
        public string Email { get; set; } = default!;
        public string Password { get; set; } = default!;
    }
}

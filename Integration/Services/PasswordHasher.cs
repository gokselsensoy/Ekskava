using Application.Abstractions.Services;
using Microsoft.AspNetCore.Identity;

namespace Integration.Services
{
    /// <summary>ASP.NET Core Identity'nin PBKDF2 tabanlı hasher'ı.</summary>
    public class PasswordHasher : IPasswordHasher
    {
        private static readonly PasswordHasher<object> Hasher = new();
        private static readonly object Dummy = new();

        public string Hash(string password) => Hasher.HashPassword(Dummy, password);

        public bool Verify(string hash, string password) =>
            Hasher.VerifyHashedPassword(Dummy, hash, password) != PasswordVerificationResult.Failed;
    }
}

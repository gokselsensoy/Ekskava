using Application.Features.Auth.Commands.ChangePassword;
using Application.Features.Auth.Commands.Login;
using Application.Features.Auth.Commands.RegisterCompany;
using Application.Features.Auth.DTOs;
using Application.Features.Auth.Queries.GetMe;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace WebApi.Controllers
{
    public class AuthController : ApiControllerBase
    {
        public AuthController(ISender sender) : base(sender) { }

        /// <summary>Yeni şirket + sahip hesabı oluşturur.</summary>
        [AllowAnonymous, EnableRateLimiting("auth")]
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterCompanyCommand command) => Ok(await Sender.Send(command));

        /// <summary>Telefon + şifre ile giriş.</summary>
        [AllowAnonymous, EnableRateLimiting("auth")]
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginCommand command) => Ok(await Sender.Send(command));

        [HttpGet("me")]
        public async Task<ActionResult<CurrentUserDto>> Me() => Ok(await Sender.Send(new GetMeQuery()));

        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand command)
        {
            await Sender.Send(command);
            return NoContent();
        }
    }
}

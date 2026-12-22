using Application.Features.Companies.Commands.UpdateCompanySettings;
using Application.Features.Companies.DTOs;
using Application.Features.Companies.Queries.GetCompanySettings;
using Application.Features.Lookups.DTOs;
using Application.Features.Lookups.Queries.GetLookups;
using Application.Features.Users.Commands.CreateUser;
using Application.Features.Users.Commands.ResetUserPassword;
using Application.Features.Users.Commands.UpdateUser;
using Application.Features.Users.DTOs;
using Application.Features.Users.Queries.GetUsers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    public class CompanyController : ApiControllerBase
    {
        public CompanyController(ISender sender) : base(sender) { }

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("settings")]
        public async Task<ActionResult<CompanySettingsDto>> GetSettings() => Ok(await Sender.Send(new GetCompanySettingsQuery()));

        [Authorize(Roles = Roles.Owner)]
        [HttpPut("settings")]
        public async Task<IActionResult> UpdateSettings([FromBody] UpdateCompanySettingsCommand command)
        {
            await Sender.Send(command);
            return NoContent();
        }

        /// <summary>Form açılır listeleri (makine, şantiye; yöneticiye ek olarak operatör, müşteri).</summary>
        [HttpGet("lookups")]
        public async Task<ActionResult<LookupsDto>> Lookups() => Ok(await Sender.Send(new GetLookupsQuery()));
    }

    [Authorize(Roles = Roles.Managers)]
    public class UsersController : ApiControllerBase
    {
        public UsersController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<ActionResult<List<UserDto>>> Get() => Ok(await Sender.Send(new GetUsersQuery()));

        [HttpPost]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateUserCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpPost("{id:guid}/reset-password")]
        public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetUserPasswordCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }
    }
}

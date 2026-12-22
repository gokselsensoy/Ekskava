using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected readonly ISender Sender;

        protected ApiControllerBase(ISender sender)
        {
            Sender = sender;
        }
    }

    public static class Roles
    {
        public const string Managers = "Owner,Manager";
        public const string Owner = "Owner";
    }
}

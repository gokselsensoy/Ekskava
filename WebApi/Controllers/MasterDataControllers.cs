using Application.Features.Customers.Commands.DeleteCustomer;
using Application.Features.Customers.Commands.SaveCustomer;
using Application.Features.Customers.DTOs;
using Application.Features.Customers.Queries.GetCustomers;
using Application.Features.Drivers.Commands.AddDriverRate;
using Application.Features.Drivers.Commands.CreateDriver;
using Application.Features.Drivers.Commands.DeleteDriver;
using Application.Features.Drivers.Commands.RemoveDriverRate;
using Application.Features.Drivers.Commands.UpdateDriver;
using Application.Features.Drivers.DTOs;
using Application.Features.Drivers.Queries.GetDriverById;
using Application.Features.Drivers.Queries.GetDrivers;
using Application.Features.Machines.Commands.AddMaintenanceRecord;
using Application.Features.Machines.Commands.CreateMachine;
using Application.Features.Machines.Commands.DeleteMachine;
using Application.Features.Machines.Commands.DeleteMaintenanceRecord;
using Application.Features.Machines.Commands.UpdateMachine;
using Application.Features.Machines.DTOs;
using Application.Features.Machines.Queries.GetMachines;
using Application.Features.Machines.Queries.GetMaintenanceRecords;
using Application.Features.Sites.Commands.DeleteSite;
using Application.Features.Sites.Commands.SaveSite;
using Application.Features.Sites.DTOs;
using Application.Features.Sites.Queries.GetSites;
using Application.Shared.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    [Authorize(Roles = Roles.Managers)]
    public class DriversController : ApiControllerBase
    {
        public DriversController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<DriverListItemDto>>> Get([FromQuery] GetDriversQuery query) => Ok(await Sender.Send(query));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<DriverDetailDto>> GetById(Guid id) => Ok(await Sender.Send(new GetDriverByIdQuery { Id = id }));

        [HttpPost]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateDriverCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDriverCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteDriverCommand { Id = id });
            return NoContent();
        }

        /// <summary>Yeni ücret tanımı. Dönen değer: yeniden hesaplanan puantaj sayısı.</summary>
        [HttpPost("{id:guid}/rates")]
        public async Task<ActionResult<int>> AddRate(Guid id, [FromBody] AddDriverRateCommand command)
        {
            command.DriverId = id;
            return Ok(await Sender.Send(command));
        }

        [HttpDelete("{id:guid}/rates/{rateId:guid}")]
        public async Task<IActionResult> RemoveRate(Guid id, Guid rateId)
        {
            await Sender.Send(new RemoveDriverRateCommand { DriverId = id, RateId = rateId });
            return NoContent();
        }
    }

    [Authorize(Roles = Roles.Managers)]
    public class MachinesController : ApiControllerBase
    {
        public MachinesController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<MachineDto>>> Get([FromQuery] GetMachinesQuery query) => Ok(await Sender.Send(query));

        [HttpPost]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateMachineCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMachineCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteMachineCommand { Id = id });
            return NoContent();
        }

        [HttpGet("maintenance")]
        public async Task<ActionResult<PaginatedResponse<MaintenanceRecordDto>>> GetMaintenance([FromQuery] GetMaintenanceRecordsQuery query) => Ok(await Sender.Send(query));

        [HttpPost("maintenance")]
        public async Task<ActionResult<Guid>> AddMaintenance([FromBody] AddMaintenanceRecordCommand command) => Ok(await Sender.Send(command));

        [HttpDelete("maintenance/{id:guid}")]
        public async Task<IActionResult> DeleteMaintenance(Guid id)
        {
            await Sender.Send(new DeleteMaintenanceRecordCommand { Id = id });
            return NoContent();
        }
    }

    [Authorize(Roles = Roles.Managers)]
    public class CustomersController : ApiControllerBase
    {
        public CustomersController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<CustomerDto>>> Get([FromQuery] GetCustomersQuery query) => Ok(await Sender.Send(query));

        [HttpPost]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateCustomerCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteCustomerCommand { Id = id });
            return NoContent();
        }
    }

    [Authorize(Roles = Roles.Managers)]
    public class SitesController : ApiControllerBase
    {
        public SitesController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<SiteDto>>> Get([FromQuery] GetSitesQuery query) => Ok(await Sender.Send(query));

        [HttpPost]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateSiteCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSiteCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteSiteCommand { Id = id });
            return NoContent();
        }
    }
}

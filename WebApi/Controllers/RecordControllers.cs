using Application.Features.Expenses.Commands.CorrectExpense;
using Application.Features.Expenses.Commands.SubmitExpense;
using Application.Features.Expenses.Commands.UpdateExpense;
using Application.Features.Expenses.Queries.GetExpenses;
using Application.Features.FuelEntries.Commands.CorrectFuelEntry;
using Application.Features.FuelEntries.Commands.SubmitFuelEntry;
using Application.Features.FuelEntries.Commands.UpdateFuelEntry;
using Application.Features.FuelEntries.Queries.GetFuelEntries;
using Application.Features.Records.Commands.ApproveRecords;
using Application.Features.Records.Commands.DeleteRecord;
using Application.Features.Records.Queries.GetRecordRevisions;
using Application.Features.WorkLogs.Commands.CorrectWorkLog;
using Application.Features.WorkLogs.Commands.SubmitWorkLog;
using Application.Features.WorkLogs.Commands.UpdateWorkLog;
using Application.Features.WorkLogs.Queries.GetPayPreview;
using Application.Features.WorkLogs.Queries.GetWorkLogById;
using Application.Features.WorkLogs.Queries.GetWorkLogPayments;
using Application.Features.WorkLogs.Queries.GetWorkLogs;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    /// <summary>Puantaj: operatör girer/düzenler (onaylanmadan önce), yönetici düzeltir/onaylar.</summary>
    public class WorkLogsController : ApiControllerBase
    {
        public WorkLogsController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] GetWorkLogsQuery query) => Ok(await Sender.Send(query));

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id) => Ok(await Sender.Send(new GetWorkLogByIdQuery { Id = id }));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("pay-preview")]
        public async Task<IActionResult> PayPreview([FromQuery] GetPayPreviewQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("{id:guid}/payments")]
        public async Task<IActionResult> Payments(Guid id) => Ok(await Sender.Send(new GetWorkLogPaymentsQuery { Id = id }));

        [HttpPost]
        public async Task<IActionResult> Submit([FromBody] SubmitWorkLogCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateWorkLogCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [Authorize(Roles = Roles.Managers)]
        [HttpPut("{id:guid}/correct")]
        public async Task<IActionResult> Correct(Guid id, [FromBody] CorrectWorkLogCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }
    }

    public class FuelEntriesController : ApiControllerBase
    {
        public FuelEntriesController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] GetFuelEntriesQuery query) => Ok(await Sender.Send(query));

        [HttpPost]
        public async Task<IActionResult> Submit([FromBody] SubmitFuelEntryCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFuelEntryCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [Authorize(Roles = Roles.Managers)]
        [HttpPut("{id:guid}/correct")]
        public async Task<IActionResult> Correct(Guid id, [FromBody] CorrectFuelEntryCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }
    }

    public class ExpensesController : ApiControllerBase
    {
        public ExpensesController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] GetExpensesQuery query) => Ok(await Sender.Send(query));

        [HttpPost]
        public async Task<IActionResult> Submit([FromBody] SubmitExpenseCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateExpenseCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [Authorize(Roles = Roles.Managers)]
        [HttpPut("{id:guid}/correct")]
        public async Task<IActionResult> Correct(Guid id, [FromBody] CorrectExpenseCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }
    }

    /// <summary>Tüm kayıt türleri için ortak işlemler: onay, silme, değişiklik geçmişi.</summary>
    public class RecordsController : ApiControllerBase
    {
        public RecordsController(ISender sender) : base(sender) { }

        [Authorize(Roles = Roles.Managers)]
        [HttpPost("approve")]
        public async Task<IActionResult> Approve([FromBody] ApproveRecordsCommand command) => Ok(await Sender.Send(command));

        [HttpDelete("{type}/{id:guid}")]
        public async Task<IActionResult> Delete(RecordType type, Guid id)
        {
            await Sender.Send(new DeleteRecordCommand { RecordType = type, Id = id });
            return NoContent();
        }

        [HttpGet("{type}/{id:guid}/revisions")]
        public async Task<IActionResult> Revisions(RecordType type, Guid id)
            => Ok(await Sender.Send(new GetRecordRevisionsQuery { RecordType = type, RecordId = id }));
    }
}

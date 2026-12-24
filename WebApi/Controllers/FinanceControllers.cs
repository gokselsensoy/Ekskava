using Application.Features.AlertRules.Commands.DeleteAlertRule;
using Application.Features.AlertRules.Commands.SaveAlertRule;
using Application.Features.AlertRules.Queries.GetAlertRules;
using Application.Features.Alerts.Commands.CloseAlert;
using Application.Features.Alerts.Queries.GetAlerts;
using Application.Features.CustomerPayments.Commands.SaveCustomerPayment;
using Application.Features.CustomerPayments.Queries.GetCustomerPayments;
using Application.Features.Dashboard.Queries.GetDashboard;
using Application.Features.Dashboard.Queries.GetDriverDashboard;
using Application.Features.DriverPayments.Commands.DeleteDriverPayment;
using Application.Features.DriverPayments.Commands.SaveDriverPayment;
using Application.Features.DriverPayments.Queries.GetDriverPayments;
using Application.Features.DriverPayments.Queries.GetPayableWorkLogs;
using Application.Features.Reports.Queries.GetCustomerBalances;
using Application.Features.Reports.Queries.GetDriverStatement;
using Application.Features.Reports.Queries.GetMachineStatement;
using Application.Features.Reports.Queries.GetOverview;
using Application.Features.Reports.Queries.GetReportExcel;
using Application.Features.Reports.Queries.GetMachineReport;
using Application.Features.Reports.Queries.GetPayrollSummary;
using Application.Features.Reports.Queries.GetSiteReport;
using Application.Features.Reports.Queries.GetSiteStatement;
using Application.Features.Settlements.Commands.CreateSettlement;
using Application.Features.Settlements.Commands.UndoSettlement;
using Application.Features.Settlements.Queries.GetSettlementDue;
using Application.Features.Settlements.Queries.GetSettlements;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    /// <summary>Operatöre yapılan ödemeler (avans, maaş, prim, kesinti, masraf iadesi).</summary>
    public class DriverPaymentsController : ApiControllerBase
    {
        public DriverPaymentsController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] GetDriverPaymentsQuery query) => Ok(await Sender.Send(query));

        /// <summary>Ödeme formu: operatörün ödemesi tamamlanmamış puantajları.</summary>
        [Authorize(Roles = Roles.Managers)]
        [HttpGet("open-worklogs")]
        public async Task<IActionResult> OpenWorkLogs([FromQuery] GetPayableWorkLogsQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDriverPaymentCommand command) => Ok(await Sender.Send(command));

        [Authorize(Roles = Roles.Managers)]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDriverPaymentCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [Authorize(Roles = Roles.Managers)]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteDriverPaymentCommand { Id = id });
            return NoContent();
        }
    }

    /// <summary>Müşterilerden alınan ödemeler ve peşinatlar.</summary>
    [Authorize(Roles = Roles.Managers)]
    public class CustomerPaymentsController : ApiControllerBase
    {
        public CustomerPaymentsController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] GetCustomerPaymentsQuery query) => Ok(await Sender.Send(query));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCustomerPaymentCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerPaymentCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteCustomerPaymentCommand { Id = id });
            return NoContent();
        }
    }

    /// <summary>Hesap kapatma: dönem için ödenecek tutar, ödeme, geri alma ve "kime ne kadar ödendi" raporu.</summary>
    [Authorize(Roles = Roles.Managers)]
    public class SettlementsController : ApiControllerBase
    {
        public SettlementsController(ISender sender) : base(sender) { }

        [HttpGet("due")]
        public async Task<IActionResult> DueList([FromQuery] GetSettlementDueListQuery query) => Ok(await Sender.Send(query));

        [HttpGet("due/{driverId:guid}")]
        public async Task<IActionResult> Due(Guid driverId, [FromQuery] GetSettlementDueQuery query)
        {
            query.DriverId = driverId;
            return Ok(await Sender.Send(query));
        }

        [HttpGet]
        public async Task<IActionResult> Report([FromQuery] GetSettlementReportQuery query) => Ok(await Sender.Send(query));

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id) => Ok(await Sender.Send(new GetSettlementByIdQuery { Id = id }));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateSettlementCommand command) => Ok(await Sender.Send(command));

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Undo(Guid id)
        {
            await Sender.Send(new UndoSettlementCommand { Id = id });
            return NoContent();
        }
    }

    [Authorize(Roles = Roles.Managers)]
    public class AlertRulesController : ApiControllerBase
    {
        public AlertRulesController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get() => Ok(await Sender.Send(new GetAlertRulesQuery()));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAlertRuleCommand command) => Ok(await Sender.Send(command));

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAlertRuleCommand command)
        {
            command.Id = id;
            await Sender.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Sender.Send(new DeleteAlertRuleCommand { Id = id });
            return NoContent();
        }
    }

    [Authorize(Roles = Roles.Managers)]
    public class AlertsController : ApiControllerBase
    {
        public AlertsController(ISender sender) : base(sender) { }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] GetAlertsQuery query) => Ok(await Sender.Send(query));

        [HttpPost("close")]
        public async Task<IActionResult> Close([FromBody] CloseAlertCommand command)
        {
            await Sender.Send(command);
            return NoContent();
        }
    }

    public class ReportsController : ApiControllerBase
    {
        public ReportsController(ISender sender) : base(sender) { }

        /// <summary>Operatör hesap ekstresi (operatör yalnızca kendisininkini görür).</summary>
        [HttpGet("driver-statement")]
        public async Task<IActionResult> DriverStatement([FromQuery] GetDriverStatementQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("payroll")]
        public async Task<IActionResult> Payroll([FromQuery] GetPayrollSummaryQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("machines")]
        public async Task<IActionResult> Machines([FromQuery] GetMachineReportQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("sites")]
        public async Task<IActionResult> Sites([FromQuery] GetSiteReportQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("site-statement")]
        public async Task<IActionResult> SiteStatement([FromQuery] GetSiteStatementQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("overview")]
        public async Task<IActionResult> Overview([FromQuery] GetOverviewQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("customers")]
        public async Task<IActionResult> Customers([FromQuery] GetCustomerBalancesQuery query) => Ok(await Sender.Send(query));

        [Authorize(Roles = Roles.Managers)]
        [HttpGet("machine-statement")]
        public async Task<IActionResult> MachineStatement([FromQuery] GetMachineStatementQuery query) => Ok(await Sender.Send(query));

        /// <summary>Raporun Excel dosyası.</summary>
        [Authorize(Roles = Roles.Managers)]
        [HttpGet("excel")]
        public async Task<IActionResult> Excel([FromQuery] GetReportExcelQuery query)
        {
            var file = await Sender.Send(query);
            return File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName);
        }
    }

    public class DashboardController : ApiControllerBase
    {
        public DashboardController(ISender sender) : base(sender) { }

        [Authorize(Roles = Roles.Managers)]
        [HttpGet]
        public async Task<IActionResult> Get() => Ok(await Sender.Send(new GetDashboardQuery()));

        [HttpGet("driver")]
        public async Task<IActionResult> Driver() => Ok(await Sender.Send(new GetDriverDashboardQuery()));
    }
}

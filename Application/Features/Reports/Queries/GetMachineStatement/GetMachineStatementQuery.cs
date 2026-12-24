using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Reports.DTOs;
using Application.Features.Reports.Queries.GetMachineReport;
using Application.Shared.Security;
using Domain.Entities;
using MediatR;

namespace Application.Features.Reports.Queries.GetMachineStatement
{
    public class MachineStatementDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public MachineReportItemDto Summary { get; set; } = default!;
        public List<WorkLineDto> Lines { get; set; } = new();
        public List<FuelLineDto> Fuel { get; set; } = new();
        public List<MaintenanceLineDto> Maintenance { get; set; } = new();
    }

    /// <summary>Tek makinenin dönem dökümü: çalışmalar, yakıt ve bakım.</summary>
    public class GetMachineStatementQuery : DateRangeQuery, IRequest<MachineStatementDto>
    {
        public Guid MachineId { get; set; }
    }

    public class GetMachineStatementQueryValidator : DateRangeQueryValidator<GetMachineStatementQuery> { }

    public class GetMachineStatementQueryHandler : IRequestHandler<GetMachineStatementQuery, MachineStatementDto>
    {
        private readonly IReportQueryRepository _repository;
        private readonly ISender _sender;
        private readonly ICurrentUserService _currentUser;

        public GetMachineStatementQueryHandler(IReportQueryRepository repository, ISender sender, ICurrentUserService currentUser)
        {
            _repository = repository;
            _sender = sender;
            _currentUser = currentUser;
        }

        public async Task<MachineStatementDto> Handle(GetMachineStatementQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var report = await _sender.Send(new GetMachineReportQuery { From = r.From, To = r.To }, ct);
            return new MachineStatementDto
            {
                From = r.From,
                To = r.To,
                Summary = report.Machines.FirstOrDefault(x => x.MachineId == r.MachineId) ?? throw new NotFoundException(nameof(Machine), r.MachineId),
                Lines = await _repository.GetWorkLinesAsync(new WorkLineFilter { From = r.From, To = r.To, MachineId = r.MachineId }, ct),
                Fuel = await _repository.GetFuelLinesAsync(r.From, r.To, r.MachineId, ct),
                Maintenance = await _repository.GetMaintenanceLinesAsync(r.From, r.To, r.MachineId, ct)
            };
        }
    }
}

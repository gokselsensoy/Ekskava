using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.WorkLogs.Commands.UpdateWorkLog
{
    public class UpdateWorkLogCommandHandler : IRequestHandler<UpdateWorkLogCommand>
    {
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IDriverRepository _driverRepository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Site> _siteRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateWorkLogCommandHandler(IWorkLogRepository workLogRepository, IDriverRepository driverRepository, IRepository<Machine> machineRepository,
            IRepository<Site> siteRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _workLogRepository = workLogRepository;
            _driverRepository = driverRepository;
            _machineRepository = machineRepository;
            _siteRepository = siteRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateWorkLogCommand request, CancellationToken cancellationToken)
        {
            var driverId = _currentUser.RequireDriverId();
            var log = await _workLogRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(WorkLog), request.Id);
            if (request.MachineId is { } mid && await _machineRepository.GetByIdAsync(mid, cancellationToken) is null)
                throw new NotFoundException(nameof(Machine), mid);
            if (request.SiteId is { } sid && await _siteRepository.GetByIdAsync(sid, cancellationToken) is null)
                throw new NotFoundException(nameof(Site), sid);

            if (!string.IsNullOrWhiteSpace(request.ExternalMachine))
            {
                var driver = await _driverRepository.GetByIdAsync(driverId, cancellationToken) ?? throw new NotFoundException(nameof(Driver), driverId);
                driver.EnsureCanUseExternalMachine(request.ExternalMachine);
            }
            log.UpdateByDriver(driverId, request.ToDetails());
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

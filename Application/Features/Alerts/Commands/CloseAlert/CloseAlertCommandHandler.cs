using Application.Abstractions.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Alerts.Commands.CloseAlert
{
    public class CloseAlertCommandHandler : IRequestHandler<CloseAlertCommand>
    {
        private readonly IRepository<Alert> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CloseAlertCommandHandler(IRepository<Alert> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(CloseAlertCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            foreach (var id in request.Ids.Distinct())
            {
                var alert = await _repository.GetByIdAsync(id, cancellationToken);
                if (alert is null) continue;
                if (request.Status == AlertStatus.Open) alert.Reopen();
                else if (alert.Status == AlertStatus.Open) alert.Close(request.Status, _currentUser.UserId, request.Note);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

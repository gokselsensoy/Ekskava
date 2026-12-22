using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.AlertRules.Commands.DeleteAlertRule
{
    public class DeleteAlertRuleCommandHandler : IRequestHandler<DeleteAlertRuleCommand>
    {
        private readonly IAlertRuleRepository _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteAlertRuleCommandHandler(IAlertRuleRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteAlertRuleCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var rule = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(AlertRule), request.Id);
            _repository.Delete(rule);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

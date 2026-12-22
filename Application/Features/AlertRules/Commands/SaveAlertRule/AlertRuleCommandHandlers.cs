using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.AlertRules.Commands.SaveAlertRule
{
    public class CreateAlertRuleCommandHandler : IRequestHandler<CreateAlertRuleCommand, Guid>
    {
        private readonly IAlertRuleRepository _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateAlertRuleCommandHandler(IAlertRuleRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateAlertRuleCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var rule = AlertRule.Create(_currentUser.RequireCompanyId(), r.Name, r.Metric, r.Operator, r.Threshold, r.Severity, r.MachineType);
            rule.SetActive(r.IsActive);
            _repository.Add(rule);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return rule.Id;
        }
    }

    public class UpdateAlertRuleCommandHandler : IRequestHandler<UpdateAlertRuleCommand>
    {
        private readonly IAlertRuleRepository _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateAlertRuleCommandHandler(IAlertRuleRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateAlertRuleCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var rule = await _repository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(AlertRule), r.Id);
            rule.Update(r.Name, r.Metric, r.Operator, r.Threshold, r.Severity, r.MachineType);
            rule.SetActive(r.IsActive);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

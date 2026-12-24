using Application.Abstractions.Messaging;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.CustomerPayments.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.CustomerPayments.Commands.SaveCustomerPayment
{
    public class CreateCustomerPaymentCommand : CustomerPaymentInput, ICommand<Guid> { }

    public class UpdateCustomerPaymentCommand : CustomerPaymentInput, ICommand
    {
        public Guid Id { get; set; }
    }

    public class DeleteCustomerPaymentCommand : ICommand
    {
        public Guid Id { get; set; }
    }

    public class CreateCustomerPaymentCommandValidator : CustomerPaymentInputValidator<CreateCustomerPaymentCommand> { }
    public class UpdateCustomerPaymentCommandValidator : CustomerPaymentInputValidator<UpdateCustomerPaymentCommand> { }

    public class CustomerPaymentCommandHandlers : IRequestHandler<CreateCustomerPaymentCommand, Guid>,
        IRequestHandler<UpdateCustomerPaymentCommand>, IRequestHandler<DeleteCustomerPaymentCommand>
    {
        private readonly ICustomerPaymentRepository _repository;
        private readonly IRepository<Customer> _customers;
        private readonly IRepository<Site> _sites;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CustomerPaymentCommandHandlers(ICustomerPaymentRepository repository, IRepository<Customer> customers, IRepository<Site> sites, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _customers = customers;
            _sites = sites;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateCustomerPaymentCommand r, CancellationToken ct)
        {
            await CheckAsync(r, ct);
            var payment = CustomerPayment.Create(_currentUser.RequireCompanyId(), r.CustomerId, r.SiteId, r.Date, r.Type, r.Amount, r.Method, r.Description);
            _repository.Add(payment);
            await _unitOfWork.SaveChangesAsync(ct);
            return payment.Id;
        }

        public async Task Handle(UpdateCustomerPaymentCommand r, CancellationToken ct)
        {
            await CheckAsync(r, ct);
            var payment = await _repository.GetByIdAsync(r.Id, ct) ?? throw new NotFoundException(nameof(CustomerPayment), r.Id);
            payment.Update(r.CustomerId, r.SiteId, r.Date, r.Type, r.Amount, r.Method, r.Description);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        public async Task Handle(DeleteCustomerPaymentCommand r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var payment = await _repository.GetByIdAsync(r.Id, ct) ?? throw new NotFoundException(nameof(CustomerPayment), r.Id);
            _repository.Delete(payment);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        private async Task CheckAsync(CustomerPaymentInput r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            if (await _customers.GetByIdAsync(r.CustomerId, ct) is null) throw new NotFoundException(nameof(Customer), r.CustomerId);
            if (r.SiteId is not { } siteId) return;
            var site = await _sites.GetByIdAsync(siteId, ct) ?? throw new NotFoundException(nameof(Site), siteId);
            if (site.CustomerId != r.CustomerId) throw new BusinessRuleException("Seçilen şantiye bu müşteriye ait değil.");
        }
    }
}

using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Sites.Commands.SaveSite
{
    public class CreateSiteCommandHandler : IRequestHandler<CreateSiteCommand, Guid>
    {
        private readonly IRepository<Site> _repository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateSiteCommandHandler(IRepository<Site> repository, IRepository<Customer> customerRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _customerRepository = customerRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateSiteCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            if (r.CustomerId is { } cid && await _customerRepository.GetByIdAsync(cid, cancellationToken) is null)
                throw new NotFoundException(nameof(Customer), cid);

            var customerId = r.CustomerId;
            if (customerId is null && !string.IsNullOrWhiteSpace(r.NewCustomerName))
            {
                // Puantaj girerken hızlı ekleme: müşteri ve şantiye birlikte kaydedilir.
                var customer = Customer.Create(_currentUser.RequireCompanyId(), r.NewCustomerName, null, null, null);
                _customerRepository.Add(customer);
                customerId = customer.Id;
            }

            var site = Site.Create(_currentUser.RequireCompanyId(), r.Name);
            site.Update(r.Name, customerId, r.Address, r.StartDate, r.EndDate, r.DumpSite, r.PricePerTrip, r.Notes);
            site.ChangeStatus(r.Status);
            _repository.Add(site);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return site.Id;
        }
    }

    public class UpdateSiteCommandHandler : IRequestHandler<UpdateSiteCommand>
    {
        private readonly IRepository<Site> _repository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly ICustomerPaymentRepository _payments;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateSiteCommandHandler(IRepository<Site> repository, IRepository<Customer> customerRepository, ICustomerPaymentRepository payments, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _customerRepository = customerRepository;
            _payments = payments;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateSiteCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var site = await _repository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(Site), r.Id);
            if (r.CustomerId is { } cid && await _customerRepository.GetByIdAsync(cid, cancellationToken) is null)
                throw new NotFoundException(nameof(Customer), cid);
            if (site.CustomerId != r.CustomerId && await _payments.AnyAsync(null, site.Id, cancellationToken))
                throw new BusinessRuleException("Bu şantiyeye girilmiş müşteri ödemesi var, müşterisi değiştirilemez.");
            site.Update(r.Name, r.CustomerId, r.Address, r.StartDate, r.EndDate, r.DumpSite, r.PricePerTrip, r.Notes);
            site.ChangeStatus(r.Status);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

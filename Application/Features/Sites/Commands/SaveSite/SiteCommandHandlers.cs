using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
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

            var site = Site.Create(_currentUser.RequireCompanyId(), r.Name);
            site.Update(r.Name, r.CustomerId, r.Address, r.StartDate, r.EndDate, r.DumpSite, r.PricePerTrip, r.Notes);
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
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateSiteCommandHandler(IRepository<Site> repository, IRepository<Customer> customerRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _customerRepository = customerRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateSiteCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var site = await _repository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(Site), r.Id);
            if (r.CustomerId is { } cid && await _customerRepository.GetByIdAsync(cid, cancellationToken) is null)
                throw new NotFoundException(nameof(Customer), cid);
            site.Update(r.Name, r.CustomerId, r.Address, r.StartDate, r.EndDate, r.DumpSite, r.PricePerTrip, r.Notes);
            site.ChangeStatus(r.Status);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

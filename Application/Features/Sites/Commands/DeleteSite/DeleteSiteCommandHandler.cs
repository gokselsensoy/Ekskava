using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Sites.Commands.DeleteSite
{
    public class DeleteSiteCommandHandler : IRequestHandler<DeleteSiteCommand>
    {
        private readonly IRepository<Site> _repository;
        private readonly ICustomerPaymentRepository _payments;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteSiteCommandHandler(IRepository<Site> repository, ICustomerPaymentRepository payments, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _payments = payments;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteSiteCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var site = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Site), request.Id);
            if (await _payments.AnyAsync(null, site.Id, cancellationToken))
                throw new BusinessRuleException("Bu şantiyeye girilmiş müşteri ödemesi var. Silmek yerine durumunu Tamamlandı yapabilirsiniz.");
            _repository.Delete(site);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

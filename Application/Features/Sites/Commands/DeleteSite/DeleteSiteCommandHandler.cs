using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Sites.Commands.DeleteSite
{
    public class DeleteSiteCommandHandler : IRequestHandler<DeleteSiteCommand>
    {
        private readonly IRepository<Site> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteSiteCommandHandler(IRepository<Site> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteSiteCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var site = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Site), request.Id);
            _repository.Delete(site);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

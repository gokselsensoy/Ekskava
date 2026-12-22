using Application.Abstractions.Services;
using Application.Features.Records.Services;
using Application.Shared.Security;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Records.Commands.ApproveRecords
{
    public class ApproveRecordsCommandHandler : IRequestHandler<ApproveRecordsCommand, int>
    {
        private readonly RecordLoader _loader;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public ApproveRecordsCommandHandler(RecordLoader loader, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _loader = loader;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<int> Handle(ApproveRecordsCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var count = 0;
            foreach (var id in request.Ids.Distinct())
            {
                var record = await _loader.GetAsync(request.RecordType, id, cancellationToken);
                if (record is null) continue;
                if (request.Approve) record.Approve(_currentUser.UserId); else record.Unapprove();
                count++;
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return count;
        }
    }
}

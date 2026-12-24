using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.WorkLogs.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.WorkLogs.Queries.GetWorkLogPayments
{
    /// <summary>Bir puantaja yapılan ödemeler (kısmi ödemeler ve varsa kalanı kapatan hesap kapatma).</summary>
    public class GetWorkLogPaymentsQuery : IRequest<List<WorkLogPaymentDto>>
    {
        public Guid Id { get; set; }
    }

    public class GetWorkLogPaymentsQueryHandler : IRequestHandler<GetWorkLogPaymentsQuery, List<WorkLogPaymentDto>>
    {
        private readonly IWorkLogQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetWorkLogPaymentsQueryHandler(IWorkLogQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task<List<WorkLogPaymentDto>> Handle(GetWorkLogPaymentsQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            return _repository.GetPaymentsAsync(request.Id, ct);
        }
    }
}

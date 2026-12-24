using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.DriverPayments.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.DriverPayments.Queries.GetPayableWorkLogs
{
    /// <summary>Operatörün ödemesi tamamlanmamış puantajları. PaymentId verilirse o ödemenin kapattıkları da listelenir (düzenleme).</summary>
    public class GetPayableWorkLogsQuery : IRequest<List<PayableWorkLogDto>>
    {
        public Guid DriverId { get; set; }
        public Guid? PaymentId { get; set; }
    }

    public class GetPayableWorkLogsQueryHandler : IRequestHandler<GetPayableWorkLogsQuery, List<PayableWorkLogDto>>
    {
        private readonly IDriverPaymentQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetPayableWorkLogsQueryHandler(IDriverPaymentQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task<List<PayableWorkLogDto>> Handle(GetPayableWorkLogsQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            return _repository.GetPayableWorkLogsAsync(request.DriverId, request.PaymentId, ct);
        }
    }
}

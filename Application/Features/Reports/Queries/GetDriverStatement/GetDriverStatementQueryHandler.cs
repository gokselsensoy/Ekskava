using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Reports.DTOs;
using Application.Features.Reports.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Exceptions;
using MediatR;

namespace Application.Features.Reports.Queries.GetDriverStatement
{
    public class GetDriverStatementQueryHandler : IRequestHandler<GetDriverStatementQuery, DriverStatementDto>
    {
        private readonly IReportQueryRepository _reportRepository;
        private readonly ICompanyQueryRepository _companyQueryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetDriverStatementQueryHandler(IReportQueryRepository reportRepository, ICompanyQueryRepository companyQueryRepository, ICurrentUserService currentUser)
        {
            _reportRepository = reportRepository;
            _companyQueryRepository = companyQueryRepository;
            _currentUser = currentUser;
        }

        public async Task<DriverStatementDto> Handle(GetDriverStatementQuery request, CancellationToken ct)
        {
            if (!_currentUser.IsManager() && !await _companyQueryRepository.ShowEarningsToDriversAsync(ct))
                throw new ForbiddenAccessException("Kazanç bilgileri yöneticiniz tarafından kapatılmış.");

            var driverId = _currentUser.ScopeDriverFilter(request.DriverId) ?? throw new BusinessRuleException("Operatör seçilmelidir.");
            var driver = (await _reportRepository.GetDriversAsync(driverId, ct)).FirstOrDefault() ?? throw new NotFoundException(nameof(Driver), driverId);
            var rates = await _reportRepository.GetDriverRatesAsync(driverId, ct);
            var period = (await _reportRepository.GetDriverMoneyAsync(request.From, request.To, driverId, ct)).FirstOrDefault();
            var before = (await _reportRepository.GetDriverMoneyAsync(null, request.From.AddDays(-1), driverId, ct)).FirstOrDefault();

            var reimbursements = await _reportRepository.GetReimbursementLinesAsync(driverId, request.From, request.To, ct);
            foreach (var line in reimbursements.Where(x => x.Kind.StartsWith("Masraf ("))) // "Masraf (Food)" → "Masraf (Yemek)"
                line.Kind = $"Masraf ({ReportLabels.Category(line.Kind[8..^1])})";

            return new DriverStatementDto
            {
                From = request.From,
                To = request.To,
                Balance = DriverBalanceCalculator.Build(driver, period, before, rates, request.From, request.To),
                Lines = await _reportRepository.GetDriverStatementLinesAsync(driverId, request.From, request.To, ct),
                Reimbursements = reimbursements,
                Payments = await _reportRepository.GetPaymentLinesAsync(driverId, request.From, request.To, ct)
            };
        }
    }
}

using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Reports.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Reports.Queries.GetCustomerBalances
{
    /// <summary>Müşteri bazında faturalanan iş, alınan ödeme/peşinat ve kalan.</summary>
    public class GetCustomerBalancesQuery : DateRangeQuery, IRequest<CustomerBalancesDto> { }

    public class GetCustomerBalancesQueryValidator : DateRangeQueryValidator<GetCustomerBalancesQuery> { }

    public class GetCustomerBalancesQueryHandler : IRequestHandler<GetCustomerBalancesQuery, CustomerBalancesDto>
    {
        private readonly IReportQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetCustomerBalancesQueryHandler(IReportQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public async Task<CustomerBalancesDto> Handle(GetCustomerBalancesQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var before = r.From.AddDays(-1);
            var billedBefore = await _repository.GetBillingTotalsAsync(null, before, false, ct);
            var billed = await _repository.GetBillingTotalsAsync(r.From, r.To, false, ct);
            var paidBefore = await _repository.GetCustomerPaymentTotalsAsync(null, before, ct);
            var paid = await _repository.GetCustomerPaymentTotalsAsync(r.From, r.To, ct);
            var names = (await _repository.GetCustomerNamesAsync(ct)).ToDictionary(x => x.Id, x => x.Name);

            var ids = names.Keys.Select(x => (Guid?)x)
                .Concat(new[] { billedBefore, billed, paidBefore, paid }.SelectMany(x => x).Select(x => x.CustomerId)).Distinct();
            static decimal Sum(List<CustomerMoneyRow> rows, Guid? id) => rows.Where(x => x.CustomerId == id).Sum(x => x.Amount);

            var list = ids.Select(id =>
            {
                var advance = paid.Where(x => x.CustomerId == id).Sum(x => x.AdvanceAmount);
                var row = new CustomerBalanceDto
                {
                    CustomerId = id,
                    CustomerName = id is { } g ? names.GetValueOrDefault(g, "Silinmiş müşteri") : "Müşterisi belirtilmemiş işler",
                    OpeningBalance = Sum(billedBefore, id) - Sum(paidBefore, id),
                    Billed = Sum(billed, id),
                    AdvanceReceived = advance,
                    PaymentReceived = Sum(paid, id) - advance
                };
                row.ClosingBalance = row.OpeningBalance + row.Billed - row.AdvanceReceived - row.PaymentReceived;
                return row;
            })
            .Where(x => x.OpeningBalance != 0 || x.Billed != 0 || x.AdvanceReceived != 0 || x.PaymentReceived != 0)
            .OrderBy(x => x.CustomerId is null).ThenByDescending(x => x.ClosingBalance).ToList();

            return new CustomerBalancesDto
            {
                From = r.From, To = r.To, Customers = list,
                Total = new CustomerBalanceDto
                {
                    CustomerName = "Toplam",
                    OpeningBalance = list.Sum(x => x.OpeningBalance), Billed = list.Sum(x => x.Billed), AdvanceReceived = list.Sum(x => x.AdvanceReceived),
                    PaymentReceived = list.Sum(x => x.PaymentReceived), ClosingBalance = list.Sum(x => x.ClosingBalance)
                },
                Receivable = list.Where(x => x.ClosingBalance > 0).Sum(x => x.ClosingBalance),
                Prepaid = -list.Where(x => x.ClosingBalance < 0).Sum(x => x.ClosingBalance)
            };
        }
    }
}

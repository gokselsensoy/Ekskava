using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Expenses.Commands.SubmitExpense
{
    public class SubmitExpenseCommandHandler : IRequestHandler<SubmitExpenseCommand, Guid>
    {
        private readonly IRepository<Expense> _repository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public SubmitExpenseCommandHandler(IRepository<Expense> repository, IRepository<Driver> driverRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(SubmitExpenseCommand request, CancellationToken cancellationToken)
        {
            var companyId = _currentUser.RequireCompanyId();
            var driverId = _currentUser.IsManager() ? request.DriverId : _currentUser.RequireDriverId();
            if (driverId is { } did && await _driverRepository.GetByIdAsync(did, cancellationToken) is null)
                throw new NotFoundException(nameof(Driver), did);

            var expense = Expense.Submit(companyId, driverId, request.ToDetails());
            // Yöneticinin girdiği masraf doğrudan onaylı sayılır.
            if (_currentUser.IsManager()) expense.Approve(_currentUser.UserId);

            // Patron/yöneticinin kendi girdiği kayıt onay beklemez.
            if (_currentUser.IsManager()) expense.Approve(_currentUser.UserId);
            _repository.Add(expense);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return expense.Id;
        }
    }
}

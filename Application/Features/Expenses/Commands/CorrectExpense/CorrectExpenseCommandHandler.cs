using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Expenses.Commands.CorrectExpense
{
    public class CorrectExpenseCommandHandler : IRequestHandler<CorrectExpenseCommand>
    {
        private readonly IRepository<Expense> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CorrectExpenseCommandHandler(IRepository<Expense> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(CorrectExpenseCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var expense = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Expense), request.Id);
            expense.Correct(request.DriverId, request.ToDetails(), request.Reason);
            if (request.Approve) expense.Approve(_currentUser.UserId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}

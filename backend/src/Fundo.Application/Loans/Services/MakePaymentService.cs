using FluentValidation;
using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Mappings;

namespace Fundo.Application.Loans.Services;

public sealed class MakePaymentService : IMakePaymentService
{
    private readonly IValidator<MakePaymentRequest> _validator;
    private readonly ILoanRepository _loanRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public MakePaymentService(
        IValidator<MakePaymentRequest> validator,
        ILoanRepository loanRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider)
    {
        _validator = validator;
        _loanRepository = loanRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<LoanDto> MakePaymentAsync(
        Guid loanId,
        MakePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var loan = await _loanRepository.GetByIdAsync(loanId, cancellationToken)
            ?? throw NotFoundException.ForEntity("Loan", loanId);

        // The business rule (balance check, already-paid check) lives in the entity;
        // this service only orchestrates persistence.
        loan.ApplyPayment(request.Amount, _currentUser.UserId, _dateTimeProvider.UtcNow);

        _loanRepository.AddPayment(loan.Payments.Last());
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return loan.ToDto();
    }
}

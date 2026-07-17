using FluentValidation;
using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Mappings;
using Fundo.Domain.Loans;

namespace Fundo.Application.Loans.Services;

public sealed class CreateLoanService : ICreateLoanService
{
    private readonly IValidator<CreateLoanRequest> _validator;
    private readonly ILoanRepository _loanRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateLoanService(
        IValidator<CreateLoanRequest> validator,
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

    public async Task<LoanDto> CreateAsync(CreateLoanRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        // CreatedByUserId comes from the authenticated identity, never from the request body,
        // so a caller cannot forge who created the loan.
        var loan = Loan.Create(request.Amount, request.ApplicantName, _currentUser.UserId, _dateTimeProvider.UtcNow);

        await _loanRepository.AddAsync(loan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return loan.ToDto();
    }
}

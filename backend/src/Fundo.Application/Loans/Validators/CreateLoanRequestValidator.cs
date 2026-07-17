using FluentValidation;
using Fundo.Application.Loans.Dtos;

namespace Fundo.Application.Loans.Validators;

public sealed class CreateLoanRequestValidator : AbstractValidator<CreateLoanRequest>
{
    public CreateLoanRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0m)
            .WithMessage("Amount must be greater than zero.");

        RuleFor(x => x.ApplicantName)
            .NotEmpty()
            .WithMessage("Applicant name is required.")
            .MaximumLength(200)
            .WithMessage("Applicant name must be at most 200 characters.");
    }
}

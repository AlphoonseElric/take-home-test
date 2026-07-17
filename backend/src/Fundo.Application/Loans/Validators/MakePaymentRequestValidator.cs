using FluentValidation;
using Fundo.Application.Loans.Dtos;

namespace Fundo.Application.Loans.Validators;

public sealed class MakePaymentRequestValidator : AbstractValidator<MakePaymentRequest>
{
    public MakePaymentRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0m)
            .WithMessage("Payment amount must be greater than zero.");
    }
}

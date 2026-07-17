using Fundo.Domain.Common;

namespace Fundo.Domain.Loans.Exceptions;

public sealed class InvalidApplicantNameException : DomainException
{
    public InvalidApplicantNameException(string reason)
        : base($"Applicant name is invalid: {reason}.")
    {
    }
}

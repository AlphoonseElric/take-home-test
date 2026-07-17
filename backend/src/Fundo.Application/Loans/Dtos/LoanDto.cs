namespace Fundo.Application.Loans.Dtos;

public sealed record LoanDto(
    Guid Id,
    decimal Amount,
    decimal CurrentBalance,
    string ApplicantName,
    string Status,
    DateTime CreatedAtUtc);

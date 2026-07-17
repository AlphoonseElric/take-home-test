namespace Fundo.Application.Loans.Dtos;

public sealed class LoanQuery
{
    private const int MaxPageSize = 100;
    private int _page = 1;
    private int _pageSize = 20;

    public int Page
    {
        get => _page;
        init => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = value switch
        {
            < 1 => 20,
            > MaxPageSize => MaxPageSize,
            _ => value,
        };
    }

    /// <summary>"active" or "paid", case-insensitive. Null/empty means no filter.</summary>
    public string? Status { get; init; }

    public string? ApplicantName { get; init; }
}

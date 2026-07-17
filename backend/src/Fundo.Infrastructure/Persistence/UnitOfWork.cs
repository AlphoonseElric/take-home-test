using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly FundoDbContext _context;

    public UnitOfWork(FundoDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Keeps EF Core's concurrency exception an Infrastructure detail; the Application
            // layer only knows about ConcurrencyConflictException (see plan §5, 409 mapping).
            throw new ConcurrencyConflictException(
                "The record was modified by another request. Please reload and try again.")
            {
                Data = { ["InnerMessage"] = ex.Message },
            };
        }
    }
}

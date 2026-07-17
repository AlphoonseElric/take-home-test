namespace Fundo.Application.Common.Interfaces;

/// <summary>Abstracts wall-clock time so use cases and domain calls stay deterministic in tests.</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

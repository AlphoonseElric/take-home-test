namespace Fundo.Application.Common.Exceptions;

public sealed class NotFoundException : Exception
{
    private NotFoundException(string message) : base(message)
    {
    }

    public static NotFoundException ForEntity(string entityName, object key) =>
        new($"{entityName} '{key}' was not found.");
}

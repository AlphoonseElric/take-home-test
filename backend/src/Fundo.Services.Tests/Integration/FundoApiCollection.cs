using Xunit;

namespace Fundo.Services.Tests.Integration;

/// <summary>
/// Shares a single FundoApiFactory (and its one SQL Server container) across every test
/// class in this collection. xUnit runs classes in the same collection sequentially, which
/// is what we want since they share seeded users/state.
/// </summary>
[CollectionDefinition("Fundo API")]
public class FundoApiCollection : ICollectionFixture<FundoApiFactory>
{
}

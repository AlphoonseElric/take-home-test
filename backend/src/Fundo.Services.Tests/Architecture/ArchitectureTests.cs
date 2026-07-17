using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace Fundo.Services.Tests.Architecture;

/// <summary>
/// Turns the Clean Architecture dependency rule (see plan-backend.md §1) into something that
/// fails the build instead of just being a diagram nobody re-checks after month one.
/// </summary>
public class ArchitectureTests
{
    private const string DomainNamespace = "Fundo.Domain";
    private const string ApplicationNamespace = "Fundo.Application";
    private const string InfrastructureNamespace = "Fundo.Infrastructure";
    private const string WebApiNamespace = "Fundo.Applications.WebApi";

    private static readonly System.Reflection.Assembly DomainAssembly =
        typeof(Fundo.Domain.Loans.Loan).Assembly;

    private static readonly System.Reflection.Assembly ApplicationAssembly =
        typeof(Fundo.Application.Loans.Services.ICreateLoanService).Assembly;

    private static readonly System.Reflection.Assembly InfrastructureAssembly =
        typeof(Fundo.Infrastructure.Persistence.FundoDbContext).Assembly;

    [Fact]
    public void Domain_ShouldNotDependOnAnyOtherLayer()
    {
        var result = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOnAny(ApplicationNamespace, InfrastructureNamespace, WebApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrWebApi()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .Should()
            .NotHaveDependencyOnAny(InfrastructureNamespace, WebApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnWebApi()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .Should()
            .NotHaveDependencyOn(WebApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Domain_ShouldNotDependOnEntityFrameworkOrAspNetCore()
    {
        // The domain must stay persistence- and framework-agnostic: no EF Core attributes/
        // base types, no ASP.NET Core model binding leaking into entities.
        var result = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    private static string FailingTypes(TestResult result) =>
        result.FailingTypes is null
            ? string.Empty
            : "Failing types: " + string.Join(", ", result.FailingTypes.Select(t => t.FullName));
}

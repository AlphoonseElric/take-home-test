using Fundo.Application.Auth.Services;
using Fundo.Application.Loans.Services;
using Fundo.Application.Loans.Validators;
using Fundo.Applications.WebApi.Services;
using Fundo.Application.Common.Interfaces;
using FluentValidation;

namespace Fundo.Applications.WebApi.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Composition root for the Application layer. Kept in WebApi (not Application itself) so
    /// the Application project never needs to reference a DI container package - see the
    /// architecture tests that enforce this.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICreateLoanService, CreateLoanService>();
        services.AddScoped<IGetLoanByIdService, GetLoanByIdService>();
        services.AddScoped<IGetLoansService, GetLoansService>();
        services.AddScoped<IMakePaymentService, MakePaymentService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        services.AddValidatorsFromAssemblyContaining<CreateLoanRequestValidator>();

        return services;
    }

    public static IServiceCollection AddWebApiServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }
}

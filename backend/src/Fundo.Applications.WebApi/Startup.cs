using System.Text;
using AspNetCoreRateLimit;
using Fundo.Applications.WebApi.Extensions;
using Fundo.Applications.WebApi.Filters;
using Fundo.Applications.WebApi.Middleware;
using Fundo.Applications.WebApi.Models;
using Fundo.Infrastructure;
using Fundo.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

namespace Fundo.Applications.WebApi
{
    public class Startup
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public Startup(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers(options => options.Filters.Add<ApiResponseResultFilter>())
                .ConfigureApiBehaviorOptions(ConfigureInvalidModelStateResponse);

            services.AddWebApiServices();
            services.AddApplicationServices();
            services.AddInfrastructure(_configuration);

            ConfigureJwtAuthentication(services);
            services.AddAuthorization();

            ConfigureCors(services);
            ConfigureRateLimiting(services);

            services.AddHealthChecks()
                .AddSqlServer(
                    _configuration.GetConnectionString("FundoDb")
                        ?? throw new InvalidOperationException("Connection string 'FundoDb' is not configured."),
                    name: "sqlserver");

            services.AddEndpointsApiExplorer();
            if (_environment.IsDevelopment())
            {
                ConfigureSwagger(services);
            }
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseMiddleware<CorrelationIdMiddleware>();
            app.UseSerilogRequestLogging();
            app.UseMiddleware<ExceptionHandlingMiddleware>();
            app.UseMiddleware<SecurityHeadersMiddleware>();

            if (env.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                // Only Development binds a real HTTPS port (see launchSettings.json); the
                // container image serves plain HTTP and expects TLS to be terminated by a
                // reverse proxy/load balancer in front of it, so redirecting here would be
                // a no-op that just spams a warning on every request.
                app.UseHttpsRedirection();
            }
            else
            {
                app.UseHsts();
            }

            app.UseIpRateLimiting();

            app.UseRouting();
            app.UseCors("Frontend");

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/health");
            });
        }

        private void ConfigureJwtAuthentication(IServiceCollection services)
        {
            var jwtOptions = _configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                ?? throw new InvalidOperationException("Missing 'Jwt' configuration section.");

            if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
            {
                throw new InvalidOperationException(
                    "Jwt:Key must be configured and be at least 32 characters (256 bits) long.");
            }

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero,
                    };
                });
        }

        private void ConfigureCors(IServiceCollection services)
        {
            var allowedOrigins = _configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? Array.Empty<string>();

            services.AddCors(options =>
            {
                options.AddPolicy("Frontend", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });
        }

        private static void ConfigureInvalidModelStateResponse(ApiBehaviorOptions options)
        {
            // [ApiController] short-circuits straight to a 400 on a model-binding failure (e.g. a
            // malformed request body) before the action - and therefore ExceptionHandlingMiddleware
            // - ever runs. Without this, that one case would be the only response shape still
            // leaking ASP.NET's default ValidationProblemDetails instead of the ApiResponse envelope.
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .ToDictionary(
                        entry => entry.Key,
                        entry => entry.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

                var correlationId = context.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ContextItemKey, out var id)
                    ? id?.ToString()
                    : context.HttpContext.TraceIdentifier;

                return new BadRequestObjectResult(
                    ApiResponse.Error("VALIDATION_ERROR", "Validation failed", correlationId, errors));
            };
        }

        private void ConfigureRateLimiting(IServiceCollection services)
        {
            services.AddMemoryCache();
            services.Configure<IpRateLimitOptions>(_configuration.GetSection("IpRateLimiting"));
            services.AddInMemoryRateLimiting();
            services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
        }

        private static void ConfigureSwagger(IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Fundo Loan Management API",
                    Version = "v1",
                });

                var securityScheme = new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter a JWT access token obtained from POST /auth/login.",
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                };

                options.AddSecurityDefinition("Bearer", securityScheme);
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    { securityScheme, Array.Empty<string>() },
                });
            });
        }
    }
}

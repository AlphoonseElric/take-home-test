using Fundo.Application.Common.Interfaces;
using Fundo.Infrastructure.Persistence;
using Fundo.Infrastructure.Persistence.Seed;
using Serilog;
using Serilog.Formatting.Compact;

namespace Fundo.Applications.WebApi
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .WriteTo.Console()
                .CreateBootstrapLogger();

            try
            {
                var host = CreateHostBuilder(args).Build();

                using (var scope = host.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    var context = services.GetRequiredService<FundoDbContext>();
                    var passwordHasher = services.GetRequiredService<IPasswordHasher>();
                    var dateTimeProvider = services.GetRequiredService<IDateTimeProvider>();
                    var configuration = services.GetRequiredService<IConfiguration>();
                    var defaultPassword = configuration["Seed:DefaultPassword"];

                    if (string.IsNullOrWhiteSpace(defaultPassword))
                    {
                        throw new InvalidOperationException("Configuration 'Seed:DefaultPassword' is not set.");
                    }

                    // Applying migrations at startup keeps `docker compose up` a one-liner for
                    // this take-home. In a real deployment this would run as a separate
                    // release-pipeline step, not on every app boot (see README).
                    DatabaseSeeder
                        .SeedAsync(context, passwordHasher, dateTimeProvider, defaultPassword)
                        .GetAwaiter()
                        .GetResult();
                }

                Log.Information("Starting Fundo Loan Management API");
                host.Run();
                return 0;
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Fundo Loan Management API terminated unexpectedly");
                return 1;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseSerilog((context, serviceProvider, loggerConfiguration) =>
                {
                    loggerConfiguration
                        .ReadFrom.Configuration(context.Configuration)
                        .ReadFrom.Services(serviceProvider)
                        .Enrich.FromLogContext();

                    // Human-readable in dev; compact JSON in every other environment so
                    // container log aggregators (Docker, CI) get structured output.
                    if (context.HostingEnvironment.IsDevelopment())
                    {
                        loggerConfiguration.WriteTo.Console();
                    }
                    else
                    {
                        loggerConfiguration.WriteTo.Console(new CompactJsonFormatter());
                    }
                })
                .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>());
    }
}

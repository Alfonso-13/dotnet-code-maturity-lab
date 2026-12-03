using DotnetCodeMaturityLab.Features.AI;
using DotnetCodeMaturityLab.Features.Orders;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Configuration;

/// <summary>
/// Server-only composition. The Pages host registers browser-memory adapters instead;
/// curriculum components never choose a runtime by checking the current URL.
/// </summary>
public static class ServerServiceRegistration
{
    public static IServiceCollection AddOperationsSecurity(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddAuthorizationBuilder()
            .AddPolicy(OrderOperationsEndpoints.ReadPolicy,
                policy => policy.RequireAuthenticatedUser()
                    .RequireClaim("scope", OrderOperationsEndpoints.ReadPolicy));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(OrderOperationsEndpoints.RatePolicy, limiter =>
            {
                limiter.PermitLimit = 8;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
                limiter.AutoReplenishment = true;
            });
        });
        return services;
    }

    public static IServiceCollection AddOrders(this IServiceCollection services,
        IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHealthChecks()
            .AddCheck<OrderDatabaseHealthCheck>("orders-sqlite", tags: ["ready"]);

        var sqliteDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(sqliteDirectory);
        // The local educational host keeps development keys beside its database so
        // running it does not depend on a machine-specific user-profile key store.
        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(sqliteDirectory, "keys")));

        var connection = new SqliteConnectionStringBuilder(
            configuration.GetConnectionString("Orders") ?? "Data Source=App_Data/orders.db");
        if (!Path.IsPathRooted(connection.DataSource))
        {
            // Launchers and test hosts can use another working directory. Anchor the
            // relative path to the host root to avoid creating a second database.
            connection.DataSource = Path.Combine(environment.ContentRootPath, connection.DataSource);
        }

        services.AddDbContextFactory<OrderDbContext>(options => options.UseSqlite(connection.ConnectionString));
        services.AddScoped<IOrderStore, SqliteOrderStore>();
        services.AddScoped<CreateOrderService>();
        services.AddScoped<OrderIdempotencyService>();
        services.AddScoped<CreateOrderFlow>();
        services.AddScoped<UpdateOrderQuantityService>();
        services.AddScoped<IOrderDeliverySink, SqliteOrderDeliverySink>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<OrderOutboxProcessor>();
        if (configuration.GetValue("OrderOutbox:WorkerEnabled", false))
            services.AddHostedService<OrderOutboxWorker>();

        return services;
    }

    public static IServiceCollection AddAiAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["AI:Provider"] ?? "Simulated";
        if (!provider.Equals("Simulated", StringComparison.OrdinalIgnoreCase)
            && !provider.Equals("Gemini", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("AI:Provider must be Simulated or Gemini.");

        var realProvider = provider.Equals("Gemini", StringComparison.OrdinalIgnoreCase);
        if (realProvider && string.IsNullOrWhiteSpace(configuration["AI:ApiKey"]))
            throw new InvalidOperationException("AI:ApiKey is required when AI:Provider is Gemini.");

        if (realProvider)
        {
            // The API key travels in a custom header; do not forward it to a host
            // chosen by a provider redirect.
            services.AddHttpClient<IAiOrderSuggestionService, GeminiAiOrderSuggestionService>()
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        }
        else
        {
            services.AddSingleton<IAiOrderSuggestionService, SimulatedAiOrderSuggestionService>();
        }

        services.AddSingleton(LabHostingProfile.Server with { HasRealAiProvider = realProvider });
        services.AddScoped<IOrderLabTransport, ServerOrderLabTransport>();
        services.AddScoped<IMiddleLabEvidenceService, ServerMiddleLabEvidenceService>();
        services.AddScoped<ISeniorLabEvidenceService, ServerSeniorLabEvidenceService>();
        return services;
    }
}

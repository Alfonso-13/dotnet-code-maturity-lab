using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DotnetCodeMaturityLab.Features.Orders;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class OrderEndpointsTests
{
    [Theory]
    [InlineData("/roadmap", "Senior")]
    [InlineData("/learn/senior/idempotency", "Idempotency")]
    [InlineData("/learn/senior/ai-operations", "AI operations")]
    [InlineData("/interview/senior", "21 questions")]
    [InlineData("/labs/senior", "Operate the order flow")]
    public async Task SeniorRoutes_RenderAvailableContent(string route, string expectedText)
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            using var response = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(expectedText, await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task HealthEndpoints_ReportLiveProcessAndReachableLocalDatabase()
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            using var live = await client.GetAsync("/health/live");
            using var ready = await client.GetAsync("/health/ready");
            Assert.Equal(HttpStatusCode.OK, live.StatusCode);
            Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task OperationsEndpoint_RequiresScope_AndLimitsAuthorizedTraffic()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            "local-interview-test-signing-key-32-bytes-minimum"));
        var (factory, databasePath) = CreateFactory(services =>
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidIssuer = "senior-test-issuer",
                    ValidateAudience = true,
                    ValidAudience = "senior-test-api",
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            }));
        try
        {
            using var client = factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.GetAsync("/api/operations/outbox")).StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer", Token([]));
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/operations/outbox")).StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer", Token([new Claim("scope", OrderOperationsEndpoints.ReadPolicy)]));
            for (var request = 0; request < 8; request++)
            {
                using var allowed = await client.GetAsync("/api/operations/outbox");
                Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
            }
            using var limited = await client.GetAsync("/api/operations/outbox");
            Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }

        string Token(IEnumerable<Claim> claims) => new JwtSecurityTokenHandler().WriteToken(
            new JwtSecurityToken(
                issuer: "senior-test-issuer",
                audience: "senior-test-api",
                claims: claims,
                notBefore: DateTime.UtcNow.AddMinutes(-1),
                expires: DateTime.UtcNow.AddMinutes(5),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }

    [Fact]
    public async Task PatchQuantity_CompetingWriters_OnlyOneRevisionWins()
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            using var createdResponse = await client.PostAsJsonAsync(
                "/api/orders", new CreateOrderRequest("MONITOR-24", 1, 100m));
            var created = await createdResponse.Content.ReadFromJsonAsync<CreateOrderResponse>();
            var route = $"/api/orders/{created!.Id}/quantity";

            var responses = await Task.WhenAll(
                client.PatchAsJsonAsync(route, new UpdateOrderQuantityRequest(2, 1)),
                client.PatchAsJsonAsync(route, new UpdateOrderQuantityRequest(3, 1)));
            try
            {
                Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
                Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
                var saved = await client.GetFromJsonAsync<CreateOrderResponse>($"/api/orders/{created.Id}");
                Assert.Contains(saved!.Quantity, new[] { 2, 3 });
                Assert.Equal(2, saved.Revision);
            }
            finally
            {
                foreach (var response in responses) response.Dispose();
            }
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task PostOrder_ConcurrentReplays_CreateOneOrder()
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            async Task<HttpResponseMessage> SendAsync()
            {
                using var message = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
                {
                    Content = JsonContent.Create(new CreateOrderRequest("MONITOR-24", 1, 100m))
                };
                message.Headers.Add("Idempotency-Key", "simultaneous-retry-1");
                return await client.SendAsync(message);
            }

            var responses = await Task.WhenAll(SendAsync(), SendAsync());
            try
            {
                Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
                var ids = await Task.WhenAll(responses.Select(response =>
                    response.Content.ReadFromJsonAsync<CreateOrderResponse>()));
                Assert.Equal(ids[0]!.Id, ids[1]!.Id);
                Assert.Single((await client.GetFromJsonAsync<CreateOrderResponse[]>("/api/orders"))!);
            }
            finally
            {
                foreach (var response in responses) response.Dispose();
            }
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task PatchQuantity_StaleRevision_ReturnsConflictWithoutOverwriting()
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            using var createdResponse = await client.PostAsJsonAsync(
                "/api/orders", new CreateOrderRequest("MONITOR-24", 1, 100m));
            var created = await createdResponse.Content.ReadFromJsonAsync<CreateOrderResponse>();
            Assert.Equal(1, created!.Revision);

            using var accepted = await client.PatchAsJsonAsync(
                $"/api/orders/{created.Id}/quantity", new UpdateOrderQuantityRequest(2, created.Revision));
            using var staleRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/orders/{created.Id}/quantity")
            {
                Content = JsonContent.Create(new UpdateOrderQuantityRequest(3, created.Revision))
            };
            staleRequest.Headers.AcceptLanguage.ParseAdd("es");
            using var stale = await client.SendAsync(staleRequest);
            var persisted = await client.GetFromJsonAsync<CreateOrderResponse>($"/api/orders/{created.Id}");

            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            Assert.Contains("Conflicto de revisión de la orden", await stale.Content.ReadAsStringAsync());
            Assert.Equal(2, persisted!.Quantity);
            Assert.Equal(200m, persisted.Subtotal);
            Assert.Equal(2, persisted.Revision);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task PostOrder_ReplayedKey_ReturnsSameOrder_AndDifferentPayloadConflicts()
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            async Task<HttpResponseMessage> SendAsync(int quantity, bool spanish = false)
            {
                using var message = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
                {
                    Content = JsonContent.Create(new CreateOrderRequest("MONITOR-24", quantity, 100m))
                };
                message.Headers.Add("Idempotency-Key", "demo-retry-1");
                if (spanish) message.Headers.AcceptLanguage.ParseAdd("es");
                return await client.SendAsync(message);
            }

            using var first = await SendAsync(2);
            using var replay = await SendAsync(2);
            using var conflict = await SendAsync(3, spanish: true);
            var firstOrder = await first.Content.ReadFromJsonAsync<CreateOrderResponse>();
            var replayedOrder = await replay.Content.ReadFromJsonAsync<CreateOrderResponse>();
            var all = await client.GetFromJsonAsync<CreateOrderResponse[]>("/api/orders");

            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
            Assert.Equal("true", replay.Headers.GetValues("Idempotency-Replayed").Single());
            Assert.Equal(firstOrder!.Id, replayedOrder!.Id);
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
            Assert.Contains("Conflicto de llave de idempotencia", await conflict.Content.ReadAsStringAsync());
            Assert.Single(all!);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task PostOrder_ValidRequest_ReturnsCreatedAndPersistsOrder()
    {
        var (factory, databasePath) = CreateFactory();

        try
        {
            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/orders",
                new CreateOrderRequest("MONITOR-24", 2, 3499.90m));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.NotNull(response.Headers.Location);

            var created = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
            Assert.NotNull(created);
            Assert.Equal(6999.80m, created.Subtotal);

            var persisted = await client.GetFromJsonAsync<CreateOrderResponse>(
                response.Headers.Location);
            Assert.NotNull(persisted);
            Assert.Equal(created.Id, persisted.Id);
            Assert.Equal("MONITOR-24", persisted.ProductCode);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task PostOrder_InvalidRequest_ReturnsBadRequestWithoutPersisting()
    {
        var (factory, databasePath) = CreateFactory();

        try
        {
            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/orders",
                new CreateOrderRequest("", 0, 0m));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var orders = await client.GetFromJsonAsync<CreateOrderResponse[]>("/api/orders");
            Assert.NotNull(orders);
            Assert.Empty(orders);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task PostOrder_SpanishAcceptLanguage_LocalizesValidation()
    {
        var (factory, databasePath) = CreateFactory();
        try
        {
            using var client = factory.CreateClient();
            using var message = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
            {
                Content = JsonContent.Create(new CreateOrderRequest("", 0, 0m))
            };
            message.Headers.AcceptLanguage.ParseAdd("es");

            using var response = await client.SendAsync(message);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("El código del producto es obligatorio.", body);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task GetOrder_UnknownId_ReturnsNotFound()
    {
        var (factory, databasePath) = CreateFactory();

        try
        {
            using var client = factory.CreateClient();

            var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await factory.DisposeAsync();
            DeleteDatabase(databasePath);
        }
    }

    private static (WebApplicationFactory<Program> Factory, string DatabasePath) CreateFactory(
        Action<IServiceCollection>? configureServices = null)
    {
        var databasePath = Path.Combine(
            Path.GetTempPath(),
            $"dotnet-maturity-http-{Guid.NewGuid():N}.db");
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IDbContextFactory<OrderDbContext>>();
                    services.RemoveAll<DbContextOptions<OrderDbContext>>();
                    services.AddDbContextFactory<OrderDbContext>(options =>
                        options.UseSqlite($"Data Source={databasePath};Pooling=False"));
                    configureServices?.Invoke(services);
                });
            });

        return (factory, databasePath);
    }

    private static void DeleteDatabase(string databasePath)
    {
        File.Delete(databasePath);
        File.Delete($"{databasePath}-shm");
        File.Delete($"{databasePath}-wal");
    }
}

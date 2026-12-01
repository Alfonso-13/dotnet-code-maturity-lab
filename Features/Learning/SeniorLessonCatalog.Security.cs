using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson ApiSecurity(AppLanguage language) => Module("seguridad-api",
        Step("seguridad-api", 0, language,
            Code("Program.cs", T(language, "AUTH PIPELINE · RUNNING CODE", "PIPELINE AUTH · CÓDIGO REAL"), """
                app.UseRouting();
                app.UseAuthentication();
                app.UseAuthorization();
                app.UseRateLimiter();
                """, "good-practice"),
            Code("OrderOperationsEndpoints.cs", T(language, "ROUTE CONFIG · CODE EXCERPT", "CONFIGURACIÓN DE RUTA · EXTRACTO"), """
                .RequireAuthorization(ReadPolicy)
                .RequireRateLimiting(RatePolicy)
                .Produces<OutboxOperationsResponse>()
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status429TooManyRequests);
                """, "good-practice"),
            "Authentication establishes identity; authorization checks permission. Rate limiting is a separate control.",
            "Autenticación establece identidad; autorización comprueba permisos. Limitar solicitudes es otro control."),
        Step("seguridad-api", 1, language,
            Code("StatusMatrix.txt", T(language, "THREE DIFFERENT OUTCOMES", "TRES RESULTADOS DISTINTOS"), """
                No bearer token         -> 401 Unauthorized
                Valid JWT, no scope     -> 403 Forbidden
                Valid JWT, right scope  -> 200 OK
                More than 8 authorized requests/min -> 429 Too Many Requests
                """),
            Code("RequestTimingMiddleware.Example.cs", T(language, "TIMING MIDDLEWARE · DESIGN EXAMPLE", "MIDDLEWARE DE TIEMPO · EJEMPLO DE DISEÑO"), """
                app.Use(async (context, next) =>
                {
                    long started = Stopwatch.GetTimestamp();
                    try { await next(context); }
                    finally
                    {
                        logger.LogInformation("HTTP completed in {ElapsedMs} ms",
                            Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                    }
                });
                // Register before endpoints; never log tokens or request bodies.
                // This middleware is illustrative, not installed in Program.cs.
                """),
            "A valid signature does not grant every operation. Middleware wraps downstream work in registration order; this timing example is not installed in the local API.",
            "Una firma válida no autoriza cualquier operación. El middleware envuelve el trabajo posterior según su orden de registro; este ejemplo de tiempo no está instalado en la API local."),
        Step("seguridad-api", 2, language,
            Code("Program.cs", T(language, "POLICY · RUNNING CODE", "POLÍTICA · CÓDIGO REAL"), """
                builder.Services.AddAuthentication(
                    JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
                builder.Services.AddAuthorizationBuilder()
                    .AddPolicy("orders.operations.read", policy =>
                        policy.RequireAuthenticatedUser()
                            .RequireClaim("scope", "orders.operations.read"));
                """, "good-practice"),
            Code("Program.cs", T(language, "LOCAL LIMIT · RUNNING CODE", "LÍMITE LOCAL · CÓDIGO REAL"), """
                options.AddFixedWindowLimiter("order-operations", limiter =>
                {
                    limiter.PermitLimit = 8;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                });
                """, "good-practice"),
            "JWT is a token format, not an OAuth 2.0 flow. This local API validates a token for one route; it does not implement an authorization server or token issuance. The limiter is per process.",
            "JWT es un formato de token, no un flujo OAuth 2.0. Esta API local valida un token en una ruta; no implementa servidor de autorización ni emite tokens. El límite es por proceso."),
        Step("seguridad-api", 3, language,
            Code("OrderEndpointsTests.cs", T(language, "HTTP TEST · SUMMARY", "PRUEBA HTTP · RESUMEN"), """
                Assert.Equal(HttpStatusCode.Unauthorized, noToken.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, missingScope.StatusCode);
                Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
                Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
                // The test uses an isolated signing key, never a developer token.
                """, "good-practice"),
            null,
            "Test the actual middleware and policy through HTTP; checking a claim in a unit test is not equivalent.",
            "Prueba middleware y política mediante HTTP; revisar un claim en una prueba unitaria no equivale a eso."),
        Step("seguridad-api", 4, language,
            Code("OrderOperationsEndpoints.cs", T(language, "MINIMUM DATA · RUNNING CODE", "DATOS MÍNIMOS · CÓDIGO REAL"), """
                public sealed record OutboxOperationsResponse(
                    int Pending, int Processed, int NeedsReview,
                    int LocalReceipts);
                // No order body, product code, token, or customer note is returned.
                """, "good-practice"),
            Code("ScopeBoundary.txt", T(language, "SCOPE BOUNDARY", "LÍMITE DEL ALCANCE"), """
                POST /api/orders stays open for the local teaching lab.
                GET /api/operations/outbox is a separate protected exercise.
                No OAuth 2.0 authorization flow or token issuer is hosted here.
                GitHub Pages has no JWT API; any browser case is simulation.
                """),
            "Do not imply the open order API became production-secure because a different read endpoint has JWT.",
            "No insinúes que la API abierta ya es segura para producción porque otra ruta de lectura usa JWT."));
}

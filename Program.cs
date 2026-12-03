using DotnetCodeMaturityLab.Components;
using DotnetCodeMaturityLab.Features.Configuration;
using DotnetCodeMaturityLab.Features.Localization;
using DotnetCodeMaturityLab.Features.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton(SiteOptions.Default);
builder.Services.AddScoped<AppLanguageState>();
builder.Services.AddOperationsSecurity()
    .AddOrders(builder.Configuration, builder.Environment)
    .AddAiAssistant(builder.Configuration);

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var contextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<OrderDbContext>>();
    await OrderDatabaseInitializer.InitializeAsync(contextFactory);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// The local HTTP-only launcher has no HTTPS endpoint to redirect to. Keep
// redirection on by default outside Development; the HTTPS launch profile opts in.
if (app.Configuration.GetValue("HttpsRedirection:Enabled", !app.Environment.IsDevelopment()))
    app.UseHttpsRedirection();

// UseStaticFiles handles files outside the build manifest; MapStaticAssets serves
// manifest-known assets with the framework's compression and cache metadata.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapOrderEndpoints();
app.MapOrderOperations();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions {
    Predicate = registration => registration.Tags.Contains("ready")
});
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }

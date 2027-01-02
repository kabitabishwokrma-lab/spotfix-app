using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.BearerToken;
using SpotFix.Api.Endpoints;
using SpotFix.Contracts;
using SpotFix.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var database = builder.Configuration.GetConnectionString("SpotFix")
    ?? throw new InvalidOperationException("Set the ConnectionStrings:SpotFix connection string.");
var photoFolder = builder.Configuration["PhotoFolder"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpotFix", "photos");

builder.Services.AddProblemDetails();
builder.Services.AddSpotFix(database, photoFolder);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

// Sign-in arrives in Phase 3. Until then no tokens are issued, so every protected request is refused.
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme).AddBearerToken();
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => new HealthResponse("ok", "SpotFix API")).AllowAnonymous();
app.MapReports();
app.Run();

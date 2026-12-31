using SpotFix.Application.Abstractions;
using SpotFix.Contracts;
using SpotFix.Infrastructure.Imaging;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IImageProcessor, SkiaImageProcessor>();

var app = builder.Build();
app.UseExceptionHandler();
app.MapGet("/health", () => new HealthResponse("ok", "SpotFix API"));
app.Run();

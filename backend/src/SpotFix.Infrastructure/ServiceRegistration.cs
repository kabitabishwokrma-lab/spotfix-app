using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SpotFix.Application.Abstractions;
using SpotFix.Application.Reports;
using SpotFix.Infrastructure.Data;
using SpotFix.Infrastructure.Imaging;
using SpotFix.Infrastructure.Photos;
using SpotFix.Infrastructure.Reports;

namespace SpotFix.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddSpotFix(this IServiceCollection services, string database, string photoFolder) => services
        .AddDbContext<SpotFixDbContext>(options => options.UseNpgsql(database))
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IImageProcessor, SkiaImageProcessor>()
        .AddSingleton<IPhotoStore>(new FilePhotoStore(photoFolder))
        .AddScoped<IReportService, ReportService>();
}

using Microsoft.Extensions.DependencyInjection;
using MotoGrid.Services.Storage;

namespace MotoGrid.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all business services of the application in the DI container.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, string webRootPath)
    {
        services.AddSingleton(new FileStorageOptions
        {
            RootPath = Path.Combine(webRootPath, "uploads"),
            RequestPath = "/uploads",
        });
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        return services;
    }
}

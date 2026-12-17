using Microsoft.Extensions.DependencyInjection;
using MotoGrid.Services.Follows;
using MotoGrid.Services.Listings;
using MotoGrid.Services.Motorcycles;
using MotoGrid.Services.Posts;
using MotoGrid.Services.Storage;
using MotoGrid.Services.Users;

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

        services.AddScoped<IMotorcycleService, MotorcycleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<IFollowService, FollowService>();
        services.AddScoped<IListingService, ListingService>();

        return services;
    }
}

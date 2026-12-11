using Microsoft.Extensions.DependencyInjection;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Application.Users;
using RouteFlow.Infrastructure.Identity;
using RouteFlow.Infrastructure.Routing.Osrm;

namespace RouteFlow.Infrastructure;

public static class Inject
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("RouteFlow")));
        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
        }).AddEntityFrameworkStores<ApplicationDbContext>().AddSignInManager();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<AdminBootstrap>();

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IDeliveryRouteRepository, DeliveryRouteRepository>();

        services.AddOptions<OsrmSettings>().BindConfiguration(OsrmSettings.SectionName)
            .Validate(s => Uri.TryCreate(s.BaseUrl, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" &&
                s.TimeoutSeconds is > 0 and <= 300 && s.MaxCoordinates >= 2, "Invalid OSRM configuration.")
            .ValidateOnStart();

        services.AddTransient<IDistanceMatrixProvider>(sp => sp.GetRequiredService<OsrmMatrixProvider>());
        services.AddTransient<IRouteGeometryProvider>(sp => sp.GetRequiredService<OsrmMatrixProvider>());
        services.AddHttpClient<OsrmMatrixProvider>(
            (sp, client) =>
            {
                var settings = sp
                    .GetRequiredService<IOptions<OsrmSettings>>()
                    .Value;

                client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");

                client.Timeout = TimeSpan.FromSeconds(
                    settings.TimeoutSeconds);

                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "RouteFlow/1.0");
            }).RemoveAllLoggers();

        services.AddOptions<Routing.GeocodingSettings>().BindConfiguration("Geocoding")
            .Validate(s => !s.Enabled || (Uri.TryCreate(s.BaseUrl, UriKind.Absolute, out var uri) &&
                uri.Scheme is "http" or "https" &&
                (!uri.Host.Equals("nominatim.openstreetmap.org", StringComparison.OrdinalIgnoreCase) || s.PublicDemoDataOnly) &&
                s.TimeoutSeconds is > 0 and <= 120 &&
                System.Net.Http.Headers.ProductInfoHeaderValue.TryParse(s.UserAgent, out _)), "Invalid geocoding settings.")
            .ValidateOnStart();
        services.AddHttpClient("Nominatim", (sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<Routing.GeocodingSettings>>().Value;
            client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(settings.UserAgent);
        }).RemoveAllLoggers();
        services.AddSingleton<IGeocodingProvider, Routing.NominatimGeocoder>();
        return services;
    }
}

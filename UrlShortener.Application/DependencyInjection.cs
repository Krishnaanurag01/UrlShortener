using Microsoft.Extensions.DependencyInjection;
using UrlShortener.Application.Interfaces;
using UrlShortener.Application.Services;

namespace UrlShortener.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddSingleton<
            IShortCodeGenerator,
            Base62Encoder>();

        services.AddScoped<IUrlService, UrlService>();

        return services;
    }
}
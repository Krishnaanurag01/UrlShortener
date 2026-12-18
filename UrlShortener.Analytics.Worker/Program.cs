using Microsoft.EntityFrameworkCore;
using UrlShortener.Analytics.Worker.Configuration;
using UrlShortener.Analytics.Worker.Messaging;
using UrlShortener.Analytics.Worker.Persistence;
using UrlShortener.Analytics.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AnalyticsDbContext>(
    options =>
    {
        options.UseSqlServer(
            builder.Configuration
                .GetConnectionString("AnalyticsDb"));
    });

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(
        RabbitMqOptions.SectionName));

builder.Services.AddScoped<
    IAnalyticsService,
    AnalyticsService>();

builder.Services.AddHostedService<RabbitMqConsumer>();

var host = builder.Build();

await host.RunAsync();
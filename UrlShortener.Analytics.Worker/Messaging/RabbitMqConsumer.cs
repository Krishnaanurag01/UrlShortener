using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using UrlShortener.Contracts;
using UrlShortener.Contracts.Events;
using UrlShortener.Analytics.Worker.Configuration;
using UrlShortener.Analytics.Worker.Services;

namespace UrlShortener.Analytics.Worker.Messaging;

public class RabbitMqConsumer : BackgroundService
{
    private readonly RabbitMqOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RabbitMqConsumer> _logger;

    public RabbitMqConsumer(
        IOptions<RabbitMqOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<RabbitMqConsumer> logger)
    {
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,

            AutomaticRecoveryEnabled = true
        };

        await using var connection =
            await factory.CreateConnectionAsync(
                stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        // Declare exchange
        await channel.ExchangeDeclareAsync(
            exchange: MessagingConstants.Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Declare queue
        await channel.QueueDeclareAsync(
            queue: MessagingConstants.AnalyticsQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Bind queue to exchange
        await channel.QueueBindAsync(
            queue: MessagingConstants.AnalyticsQueue,
            exchange: MessagingConstants.Exchange,
            routingKey:
                MessagingConstants.UrlClickedRoutingKey,
            cancellationToken: stoppingToken);

        // Limit unacknowledged messages
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 10,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(
            channel);

        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                var message =
                    JsonSerializer.Deserialize<UrlClickedEvent>(
                        args.Body.Span);

                if (message is null)
                {
                    throw new InvalidOperationException(
                        "Invalid click event.");
                }

                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var analyticsService =
                    scope.ServiceProvider
                        .GetRequiredService<IAnalyticsService>();

                await analyticsService.RecordClickAsync(
                    message,
                    stoppingToken);

                await channel.BasicAckAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);

                _logger.LogInformation(
                    "Processed click for {ShortCode}, EventId: {EventId}",
                    message.ShortCode,
                    message.EventId);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Leave the message unacknowledged
                // during application shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to process click event");

                await channel.BasicNackAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: MessagingConstants.AnalyticsQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Analytics Worker is listening for click events");

        // Keep the connection and channel alive
        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }
}
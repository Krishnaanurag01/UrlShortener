using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using UrlShortener.Application.Interfaces;
using UrlShortener.Contracts;

namespace UrlShortener.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher
    : IEventPublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options; // this is needed because it holds information like hostname, creds n all

    private readonly SemaphoreSlim _semaphore = // this for handdling concurrent requests
        new(1, 1); // means only 1 is permit intially and 1 max 

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqEventPublisher(
        IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;
    }

    private async Task InitializeAsync(
        CancellationToken cancellationToken)
    {
        if (_channel?.IsOpen == true)
            return;

        if (_channel is not null)
        {
            await _channel.DisposeAsync(); //if channel is present, first dispose and create new
            _channel = null;
        }

        if (_connection?.IsOpen != true)
        {
            if (_connection is not null)
                await _connection.DisposeAsync();

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                AutomaticRecoveryEnabled = true
            };

            _connection =
                await factory.CreateConnectionAsync(
                    cancellationToken);
        }

        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _channel = await _connection.CreateChannelAsync(
            channelOptions,
            cancellationToken);

        await _channel.ExchangeDeclareAsync(
            exchange: MessagingConstants.Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await _channel.QueueDeclareAsync(
            queue: MessagingConstants.AnalyticsQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await _channel.QueueBindAsync(
            queue: MessagingConstants.AnalyticsQueue,
            exchange: MessagingConstants.Exchange,
            routingKey:
                MessagingConstants.UrlClickedRoutingKey,
            cancellationToken: cancellationToken);
    }

    public async Task PublishAsync<T>(
        T message,
        string routingKey,
        CancellationToken cancellationToken = default)
        where T : class
    {
        await _semaphore.WaitAsync(cancellationToken); // when multiple concurrent request comes, it sends only 1 forward and put others on wait

        try
        {
            await InitializeAsync(cancellationToken);

            var body =
                JsonSerializer.SerializeToUtf8Bytes(message);

            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json"
            };

            await _channel!.BasicPublishAsync(
                exchange: MessagingConstants.Exchange,
                routingKey: routingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.DisposeAsync();

        if (_connection is not null)
            await _connection.DisposeAsync();

        _semaphore.Dispose();
    }
}
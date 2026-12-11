
using System.Text;
using System.Text.Json;
using Contracts.Events;
using Microsoft.AspNetCore.SignalR;
using Notification.Service.Hubs;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Service.Messaging;

public class GradingCompletedConsumer(
    IConfiguration configuration,
    IHubContext<NotificationHub> hubContext,
    ILogger<GradingCompletedConsumer> logger) : BackgroundService
{
    private const string QueueName = "grading.completed";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost",
            Port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = configuration["RabbitMQ:Username"] ?? "guest",
            Password = configuration["RabbitMQ:Password"] ?? "guest"
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (sender, args) =>
        {
            try
            {
                var body = args.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);

                var message =
                    JsonSerializer.Deserialize<GradingCompleted>(json);

                if (message is null ||
                    string.IsNullOrWhiteSpace(message.StudentId))
                {
                    logger.LogError("Invalid grading.completed message.");

                    await channel.BasicNackAsync(
                        args.DeliveryTag,
                        multiple: false,
                        requeue: false);

                    return;
                }

                var groupName = $"student:{message.StudentId.Trim()}";

                await hubContext.Clients
                    .Group(groupName)
                    .SendAsync(
                        "GradingCompleted",
                        message,
                        stoppingToken);

                logger.LogInformation(
                    "Sent grading notification to student {StudentId}. Score: {Score}/{MaxScore}",
                    message.StudentId,
                    message.Score,
                    message.MaxScore);

                await channel.BasicAckAsync(
                    args.DeliveryTag,
                    multiple: false);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to process grading.completed message.");

                await channel.BasicNackAsync(
                    args.DeliveryTag,
                    multiple: false,
                    requeue: true);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Notification Service is listening to queue: {QueueName}",
            QueueName);

        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }
}

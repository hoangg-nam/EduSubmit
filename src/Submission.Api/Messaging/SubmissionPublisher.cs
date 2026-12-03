using System.Text;
using System.Text.Json;
using Contracts.Events;
using RabbitMQ.Client;

namespace Submission.Api.Messaging;

public class SubmissionPublisher
{
    private readonly RabbitMqConnection _connection;

    private const string QueueName = "submission.created";

    public SubmissionPublisher(RabbitMqConnection connection)
    {
        _connection = connection;
    }

    public async Task PublishAsync(SubmissionCreated message)
    {
        await using var channel = await _connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json"
        };

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body
        );
    }
}
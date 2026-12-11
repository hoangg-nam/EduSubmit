
using System.Text;
using System.Text.Json;
using Contracts.Events;
using Grading.Worker.Messaging;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration,
    GradingCompletedPublisher publisher) : BackgroundService
{
    private const string QueueName = "submission.created";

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
                    JsonSerializer.Deserialize<SubmissionCreated>(json);

                if (message is null)
                {
                    logger.LogError("Invalid submission message.");

                    await channel.BasicNackAsync(
                        args.DeliveryTag,
                        multiple: false,
                        requeue: false);

                    return;
                }

                logger.LogInformation(
                    "Received submission {SubmissionId} from student {StudentId}",
                    message.SubmissionId,
                    message.StudentId);

                // Cham bai va luu ket qua vao PostgreSQL.
                await GradeSubmissionAsync(message, stoppingToken);

                // Doc ket qua cham bai da luu.
                var completedEvent =
                    await GetGradingResultAsync(message, stoppingToken);

                // Gui su kien grading.completed sang RabbitMQ.
                if (completedEvent is not null)
                {
                    await publisher.PublishAsync(completedEvent);

                    logger.LogInformation(
                        "Published grading.completed for submission {SubmissionId}",
                        message.SubmissionId);
                }

                // Chi ACK sau khi xu ly va publish thanh cong.
                await channel.BasicAckAsync(
                    args.DeliveryTag,
                    multiple: false);

                logger.LogInformation(
                    "Grading completed for submission {SubmissionId}",
                    message.SubmissionId);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to process submission message.");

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
            "Grading Worker is listening to queue: {QueueName}",
            QueueName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task GradeSubmissionAsync(
        SubmissionCreated message,
        CancellationToken cancellationToken)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Missing PostgreSQL connection string.");

        await using var db = new NpgsqlConnection(connectionString);
        await db.OpenAsync(cancellationToken);

        await using var transaction =
            await db.BeginTransactionAsync(cancellationToken);

        decimal maxScore;

        const string findSubmissionSql = """
            SELECT a."MaxScore"
            FROM "Submissions" s
            INNER JOIN "Assignments" a
                ON s."AssignmentId" = a."Id"
            WHERE s."Id" = @submissionId
            FOR UPDATE OF s;
            """;

        await using (var command =
            new NpgsqlCommand(findSubmissionSql, db, transaction))
        {
            command.Parameters.AddWithValue(
                "submissionId", message.SubmissionId);

            var result =
                await command.ExecuteScalarAsync(cancellationToken);

            if (result is null || result == DBNull.Value)
            {
                logger.LogWarning(
                    "Submission {SubmissionId} was not found.",
                    message.SubmissionId);

                await transaction.CommitAsync(cancellationToken);
                return;
            }

            maxScore = Convert.ToDecimal(result);
        }

        const string checkResultSql = """
            SELECT EXISTS (
                SELECT 1
                FROM "GradingResults"
                WHERE "SubmissionId" = @submissionId
            );
            """;

        bool alreadyGraded;

        await using (var command =
            new NpgsqlCommand(checkResultSql, db, transaction))
        {
            command.Parameters.AddWithValue(
                "submissionId", message.SubmissionId);

            alreadyGraded =
                (bool)(await command.ExecuteScalarAsync(cancellationToken)
                    ?? false);
        }

        if (!alreadyGraded)
        {
            var score = Math.Round(maxScore * 0.85m, 2);

            const string insertResultSql = """
                INSERT INTO "GradingResults"
                    ("Id", "SubmissionId", "Score", "MaxScore",
                     "Feedback", "GradedAt")
                VALUES
                    (@id, @submissionId, @score, @maxScore,
                     @feedback, @gradedAt);
                """;

            await using var command =
                new NpgsqlCommand(insertResultSql, db, transaction);

            command.Parameters.AddWithValue("id", Guid.NewGuid());
            command.Parameters.AddWithValue(
                "submissionId", message.SubmissionId);
            command.Parameters.AddWithValue("score", score);
            command.Parameters.AddWithValue("maxScore", maxScore);
            command.Parameters.AddWithValue(
                "feedback",
                "Simulated grading: submission received and evaluated.");
            command.Parameters.AddWithValue(
                "gradedAt", DateTimeOffset.UtcNow);

            await command.ExecuteNonQueryAsync(cancellationToken);

            logger.LogInformation(
                "Score: {Score}/{MaxScore}",
                score,
                maxScore);
        }
        else
        {
            logger.LogInformation(
                "Submission {SubmissionId} was already graded.",
                message.SubmissionId);
        }

        const string updateStatusSql = """
            UPDATE "Submissions"
            SET "Status" = 'Graded'
            WHERE "Id" = @submissionId;
            """;

        await using (var command =
            new NpgsqlCommand(updateStatusSql, db, transaction))
        {
            command.Parameters.AddWithValue(
                "submissionId", message.SubmissionId);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<GradingCompleted?> GetGradingResultAsync(
        SubmissionCreated message,
        CancellationToken cancellationToken)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Missing PostgreSQL connection string.");

        await using var db = new NpgsqlConnection(connectionString);
        await db.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                gr."Score",
                gr."MaxScore",
                gr."Feedback",
                gr."GradedAt"
            FROM "GradingResults" gr
            WHERE gr."SubmissionId" = @submissionId;
            """;

        await using var command = new NpgsqlCommand(sql, db);

        command.Parameters.AddWithValue(
            "submissionId", message.SubmissionId);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            logger.LogWarning(
                "Grading result not found for submission {SubmissionId}.",
                message.SubmissionId);

            return null;
        }

        var gradedAt = reader.GetDateTime(3);

        return new GradingCompleted(
            SubmissionId: message.SubmissionId,
            AssignmentId: message.AssignmentId,
            StudentId: message.StudentId,
            Score: reader.GetDecimal(0),
            MaxScore: reader.GetDecimal(1),
            Feedback: reader.GetString(2),
            Status: "Graded",
            GradedAt: new DateTimeOffset(
                DateTime.SpecifyKind(gradedAt, DateTimeKind.Utc))
        );
    }
}

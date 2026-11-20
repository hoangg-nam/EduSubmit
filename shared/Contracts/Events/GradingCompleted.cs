namespace Contracts.Events;

public record GradingCompleted(
    Guid SubmissionId,
    int AssignmentId,
    string StudentId,
    decimal Score,
    decimal MaxScore,
    string Feedback,
    string Status,
    DateTimeOffset GradedAt
);
namespace Contracts.Events;

public record SubmissionCreated(
    Guid SubmissionId,
    int AssignmentId,
    string StudentId,
    string RepositoryUrl,
    DateTimeOffset SubmittedAt
);

namespace Submission.Api.DTOs;

public record CreateSubmissionRequest(
    string StudentId,
    string RepositoryUrl
);

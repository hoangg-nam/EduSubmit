
namespace Submission.Api.Data.Entities;

public class Submission
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int AssignmentId { get; set; }

    public string StudentId { get; set; } = string.Empty;

    public string RepositoryUrl { get; set; } = string.Empty;

    public DateTimeOffset SubmittedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public string Status { get; set; } = "Submitted";

    public Assignment Assignment { get; set; } = null!;

    public GradingResult? GradingResult { get; set; }
}

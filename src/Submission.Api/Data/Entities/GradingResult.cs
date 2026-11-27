
namespace Submission.Api.Data.Entities;

public class GradingResult
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SubmissionId { get; set; }

    public decimal Score { get; set; }

    public decimal MaxScore { get; set; }

    public string Feedback { get; set; } = string.Empty;

    public DateTimeOffset GradedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public Submission Submission { get; set; } = null!;
}

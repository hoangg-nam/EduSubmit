
namespace Submission.Api.Data.Entities;

public class Assignment
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset DueDate { get; set; }

    public decimal MaxScore { get; set; }

    public ICollection<global::Submission.Api.Data.Entities.Submission> Submissions
        { get; set; } = new List<global::Submission.Api.Data.Entities.Submission>();
}

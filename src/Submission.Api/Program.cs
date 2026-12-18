
using Microsoft.EntityFrameworkCore;
using Submission.Api.Data;
using Submission.Api.Data.Entities;
using Submission.Api.DTOs;
using SubmissionEntity = global::Submission.Api.Data.Entities.Submission;
using Submission.Api.Messaging;
using Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<SubmissionPublisher>();

var app = builder.Build();

// Apply database migrations and seed sample assignments
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    // Automatically create or update database schema
    dbContext.Database.Migrate();

    // Seed sample assignments
    if (!dbContext.Assignments.Any())
    {
        dbContext.Assignments.AddRange(
            new Assignment
            {
                Title = "Build a RESTful API",
                Description = "Create a RESTful API using ASP.NET Core.",
                DueDate = DateTimeOffset.UtcNow.AddDays(7),
                MaxScore = 10
            },
            new Assignment
            {
                Title = "Distributed Application",
                Description = "Build a distributed application using .NET.",
                DueDate = DateTimeOffset.UtcNow.AddDays(14),
                MaxScore = 10
            }
        );

        dbContext.SaveChanges();
    }
}

// API: Get all assignments
app.MapGet("/assignments", async (AppDbContext dbContext) =>
{
    var assignments = await dbContext.Assignments
        .OrderBy(a => a.Id)
        .Select(a => new
        {
            a.Id,
            a.Title,
            a.Description,
            a.DueDate,
            a.MaxScore
        })
        .ToListAsync();

    return Results.Ok(assignments);
});

// API: Submit an assignment
app.MapPost("/assignments/{id:int}/submissions",
    async (
        int id,
        CreateSubmissionRequest request,
        AppDbContext dbContext,
        SubmissionPublisher publisher) =>
{
    // Validate request
    if (string.IsNullOrWhiteSpace(request.StudentId))
    {
        return Results.BadRequest(new
        {
            message = "StudentId is required."
        });
    }

    if (string.IsNullOrWhiteSpace(request.RepositoryUrl))
    {
        return Results.BadRequest(new
        {
            message = "RepositoryUrl is required."
        });
    }

    // Check whether assignment exists
    var assignment = await dbContext.Assignments
        .FirstOrDefaultAsync(a => a.Id == id);

    if (assignment is null)
    {
        return Results.NotFound(new
        {
            message = "Assignment not found."
        });
    }

    // Create submission
    var submission = new SubmissionEntity
    {
        AssignmentId = id,
        StudentId = request.StudentId.Trim(),
        RepositoryUrl = request.RepositoryUrl.Trim(),
        SubmittedAt = DateTimeOffset.UtcNow,
        Status = "Submitted"
    };

    // Save submission to PostgreSQL
    dbContext.Submissions.Add(submission);
    await dbContext.SaveChangesAsync();

    // Create submission event
    var submissionEvent = new SubmissionCreated(
        SubmissionId: submission.Id,
        AssignmentId: submission.AssignmentId,
        StudentId: submission.StudentId,
        RepositoryUrl: submission.RepositoryUrl,
        SubmittedAt: submission.SubmittedAt
    );

    // Publish event to RabbitMQ
    await publisher.PublishAsync(submissionEvent);

    // Return created response
    return Results.Created(
        $"/submissions/{submission.Id}",
        new
        {
            submission.Id,
            submission.AssignmentId,
            submission.StudentId,
            submission.RepositoryUrl,
            submission.SubmittedAt,
            submission.Status
        });
});

// API: Get submission by ID
app.MapGet("/submissions/{id:guid}",
    async (Guid id, AppDbContext dbContext) =>
{
    var submission = await dbContext.Submissions
        .Include(s => s.Assignment)
        .Include(s => s.GradingResult)
        .FirstOrDefaultAsync(s => s.Id == id);

    if (submission is null)
    {
        return Results.NotFound(new
        {
            message = "Submission not found."
        });
    }

    return Results.Ok(new
    {
        submission.Id,
        submission.AssignmentId,
        AssignmentTitle = submission.Assignment.Title,
        submission.StudentId,
        submission.RepositoryUrl,
        submission.SubmittedAt,
        submission.Status,

        GradingResult = submission.GradingResult == null
            ? null
            : new
            {
                submission.GradingResult.Score,
                submission.GradingResult.MaxScore,
                submission.GradingResult.Feedback,
                submission.GradingResult.GradedAt
            }
    });
});

// API: Get all submissions by student ID
app.MapGet("/students/{studentId}/submissions",
    async (string studentId, AppDbContext dbContext) =>
{
    if (string.IsNullOrWhiteSpace(studentId))
    {
        return Results.BadRequest(new
        {
            message = "StudentId is required."
        });
    }

    var submissions = await dbContext.Submissions
        .Where(s => s.StudentId == studentId)
        .Include(s => s.Assignment)
        .Include(s => s.GradingResult)
        .OrderByDescending(s => s.SubmittedAt)
        .Select(s => new
        {
            s.Id,
            s.AssignmentId,
            AssignmentTitle = s.Assignment.Title,
            s.StudentId,
            s.RepositoryUrl,
            s.SubmittedAt,
            s.Status,

            GradingResult = s.GradingResult == null
                ? null
                : new
                {
                    s.GradingResult.Score,
                    s.GradingResult.MaxScore,
                    s.GradingResult.Feedback,
                    s.GradingResult.GradedAt
                }
        })
        .ToListAsync();

    return Results.Ok(submissions);
});

app.MapGet("/", () => "EduSubmit API is running!");

app.Run();

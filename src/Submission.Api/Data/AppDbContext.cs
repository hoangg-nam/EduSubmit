
using Microsoft.EntityFrameworkCore;

using AssignmentEntity = global::Submission.Api.Data.Entities.Assignment;
using SubmissionEntity = global::Submission.Api.Data.Entities.Submission;
using GradingResultEntity = global::Submission.Api.Data.Entities.GradingResult;

namespace Submission.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<AssignmentEntity> Assignments => Set<AssignmentEntity>();

    public DbSet<SubmissionEntity> Submissions => Set<SubmissionEntity>();

    public DbSet<GradingResultEntity> GradingResults => Set<GradingResultEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Assignment - Submission: One-to-Many
        modelBuilder.Entity<AssignmentEntity>()
            .HasMany(a => a.Submissions)
            .WithOne(s => s.Assignment)
            .HasForeignKey(s => s.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Submission - GradingResult: One-to-One
        modelBuilder.Entity<SubmissionEntity>()
            .HasOne(s => s.GradingResult)
            .WithOne(g => g.Submission)
            .HasForeignKey<GradingResultEntity>(g => g.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Decimal precision
        modelBuilder.Entity<AssignmentEntity>()
            .Property(a => a.MaxScore)
            .HasPrecision(10, 2);

        modelBuilder.Entity<GradingResultEntity>()
            .Property(g => g.Score)
            .HasPrecision(10, 2);

        modelBuilder.Entity<GradingResultEntity>()
            .Property(g => g.MaxScore)
            .HasPrecision(10, 2);

        // String lengths
        modelBuilder.Entity<AssignmentEntity>()
            .Property(a => a.Title)
            .HasMaxLength(200);

        modelBuilder.Entity<SubmissionEntity>()
            .Property(s => s.StudentId)
            .HasMaxLength(50);

        modelBuilder.Entity<SubmissionEntity>()
            .Property(s => s.RepositoryUrl)
            .HasMaxLength(500);

        modelBuilder.Entity<SubmissionEntity>()
            .Property(s => s.Status)
            .HasMaxLength(30);
    }
}

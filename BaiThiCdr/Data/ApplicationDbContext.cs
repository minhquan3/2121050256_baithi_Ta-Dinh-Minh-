using BaiThiCdr.Models;
using Microsoft.EntityFrameworkCore;

namespace BaiThiCdr.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();

    public DbSet<LearningOutcome> LearningOutcomes => Set<LearningOutcome>();

    public DbSet<Exam> Exams => Set<Exam>();

    public DbSet<ExamOutcome> ExamOutcomes => Set<ExamOutcome>();

    public DbSet<OutcomeResult> OutcomeResults => Set<OutcomeResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(student => student.Id);

            entity.Property(student => student.StudentCode)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(student => student.FullName)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(student => student.Email)
                .HasMaxLength(100);
            entity.Property(student => student.ClassName)
                .HasMaxLength(50);
            entity.Property(student => student.IsActive)
                .HasDefaultValue(true);

            entity.HasIndex(student => student.StudentCode)
                .IsUnique();

            entity.HasMany(student => student.OutcomeResults)
                .WithOne(result => result.Student)
                .HasForeignKey(result => result.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LearningOutcome>(entity =>
        {
            entity.HasKey(outcome => outcome.Id);

            entity.Property(outcome => outcome.OutcomeCode)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(outcome => outcome.OutcomeName)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(outcome => outcome.PassingScore)
                .HasPrecision(4, 2)
                .HasDefaultValue(5.0m);

            entity.HasIndex(outcome => outcome.OutcomeCode)
                .IsUnique();

            entity.HasMany(outcome => outcome.ExamOutcomes)
                .WithOne(examOutcome => examOutcome.LearningOutcome)
                .HasForeignKey(examOutcome => examOutcome.LearningOutcomeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Exam>(entity =>
        {
            entity.HasKey(exam => exam.Id);

            entity.Property(exam => exam.ExamCode)
                .IsRequired()
                .HasMaxLength(30);
            entity.Property(exam => exam.ExamName)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(exam => exam.IsPublished)
                .HasDefaultValue(false);

            entity.HasIndex(exam => exam.ExamCode)
                .IsUnique();

            entity.HasMany(exam => exam.ExamOutcomes)
                .WithOne(examOutcome => examOutcome.Exam)
                .HasForeignKey(examOutcome => examOutcome.ExamId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExamOutcome>(entity =>
        {
            entity.HasKey(examOutcome => examOutcome.Id);

            entity.Property(examOutcome => examOutcome.PassingScore)
                .HasPrecision(4, 2);

            entity.HasIndex(examOutcome => new { examOutcome.ExamId, examOutcome.LearningOutcomeId })
                .IsUnique();
        });

        modelBuilder.Entity<OutcomeResult>(entity =>
        {
            entity.HasKey(result => result.Id);

            entity.Property(result => result.AttemptNumber)
                .HasDefaultValue(1);
            entity.Property(result => result.Score)
                .HasPrecision(4, 2)
                .IsRequired();

            entity.HasIndex(result => new { result.StudentId, result.ExamOutcomeId, result.AttemptNumber })
                .IsUnique();

            entity.HasOne(result => result.ExamOutcome)
                .WithMany(examOutcome => examOutcome.OutcomeResults)
                .HasForeignKey(result => result.ExamOutcomeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

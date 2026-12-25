namespace BaiThiCdr.Models;

public class OutcomeResult
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int ExamOutcomeId { get; set; }

    public int AttemptNumber { get; set; } = 1;

    public decimal Score { get; set; }

    public bool IsPassed { get; set; }

    public Student Student { get; set; } = null!;

    public ExamOutcome ExamOutcome { get; set; } = null!;
}

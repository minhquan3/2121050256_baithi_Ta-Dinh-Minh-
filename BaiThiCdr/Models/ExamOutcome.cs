namespace BaiThiCdr.Models;

public class ExamOutcome
{
    public int Id { get; set; }

    public int ExamId { get; set; }

    public int LearningOutcomeId { get; set; }

    public decimal? PassingScore { get; set; }

    public Exam Exam { get; set; } = null!;

    public LearningOutcome LearningOutcome { get; set; } = null!;

    public ICollection<OutcomeResult> OutcomeResults { get; set; } = new List<OutcomeResult>();
}

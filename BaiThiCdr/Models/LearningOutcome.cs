namespace BaiThiCdr.Models;

public class LearningOutcome
{
    public int Id { get; set; }

    public string OutcomeCode { get; set; } = string.Empty;

    public string OutcomeName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal PassingScore { get; set; } = 5.0m;

    public ICollection<ExamOutcome> ExamOutcomes { get; set; } = new List<ExamOutcome>();
}

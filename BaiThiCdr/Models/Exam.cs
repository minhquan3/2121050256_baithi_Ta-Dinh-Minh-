namespace BaiThiCdr.Models;

public class Exam
{
    public int Id { get; set; }

    public string ExamCode { get; set; } = string.Empty;

    public string ExamName { get; set; } = string.Empty;

    public DateTime ExamDate { get; set; }

    public string? Description { get; set; }

    public bool IsPublished { get; set; }

    public ICollection<ExamOutcome> ExamOutcomes { get; set; } = new List<ExamOutcome>();
}

namespace BaiThiCdr.Models;

public class Student
{
    public int Id { get; set; }

    public string StudentCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    public string? Email { get; set; }

    public string? ClassName { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<OutcomeResult> OutcomeResults { get; set; } = new List<OutcomeResult>();
}

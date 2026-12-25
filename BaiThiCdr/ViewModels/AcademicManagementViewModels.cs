using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using BaiThiCdr.Models;

namespace BaiThiCdr.ViewModels;

public sealed class LearningOutcomeIndexViewModel
{
    public string? SearchTerm { get; set; }

    public IReadOnlyList<LearningOutcome> LearningOutcomes { get; set; } = Array.Empty<LearningOutcome>();
}

public sealed class LearningOutcomeFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã chuẩn đầu ra.")]
    [StringLength(20, ErrorMessage = "Mã chuẩn đầu ra không được vượt quá 20 ký tự.")]
    [Display(Name = "Mã chuẩn đầu ra")]
    public string OutcomeCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên chuẩn đầu ra.")]
    [StringLength(200, ErrorMessage = "Tên chuẩn đầu ra không được vượt quá 200 ký tự.")]
    [Display(Name = "Tên chuẩn đầu ra")]
    public string OutcomeName { get; set; } = string.Empty;

    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm đạt.")]
    [Range(typeof(decimal), "0", "10", ErrorMessage = "Điểm đạt phải nằm trong khoảng từ 0 đến 10.")]
    [Display(Name = "Điểm đạt")]
    public decimal? PassingScore { get; set; } = 5.0m;
}

public sealed class LearningOutcomeDeleteViewModel
{
    public LearningOutcome LearningOutcome { get; set; } = null!;

    public bool IsUsedByExam { get; set; }
}

public sealed class ExamIndexViewModel
{
    public string? SearchTerm { get; set; }

    public IReadOnlyList<Exam> Exams { get; set; } = Array.Empty<Exam>();
}

public sealed class ExamFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã kỳ thi.")]
    [StringLength(30, ErrorMessage = "Mã kỳ thi không được vượt quá 30 ký tự.")]
    [Display(Name = "Mã kỳ thi")]
    public string ExamCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên kỳ thi.")]
    [StringLength(200, ErrorMessage = "Tên kỳ thi không được vượt quá 200 ký tự.")]
    [Display(Name = "Tên kỳ thi")]
    public string ExamName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ngày thi.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày thi")]
    public DateTime? ExamDate { get; set; }

    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Công bố kỳ thi")]
    public bool IsPublished { get; set; }

    [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một chuẩn đầu ra.")]
    [Display(Name = "Chuẩn đầu ra áp dụng")]
    public List<int> SelectedLearningOutcomeIds { get; set; } = [];

    [BindNever]
    public IReadOnlyList<LearningOutcomeOptionViewModel> AvailableLearningOutcomes { get; set; } =
        Array.Empty<LearningOutcomeOptionViewModel>();
}

public sealed class LearningOutcomeOptionViewModel
{
    public int Id { get; set; }

    public string OutcomeCode { get; set; } = string.Empty;

    public string OutcomeName { get; set; } = string.Empty;

    public decimal PassingScore { get; set; }

    public bool IsLockedByResults { get; set; }
}

public sealed class ExamDeleteViewModel
{
    public Exam Exam { get; set; } = null!;

    public bool HasResults { get; set; }
}

public sealed class ResultIndexViewModel
{
    public string? SearchTerm { get; set; }

    public int? ExamId { get; set; }

    public int? LearningOutcomeId { get; set; }

    public IReadOnlyList<ResultListItemViewModel> Results { get; set; } =
        Array.Empty<ResultListItemViewModel>();

    public IReadOnlyList<SelectListItem> Exams { get; set; } = Array.Empty<SelectListItem>();

    public IReadOnlyList<SelectListItem> LearningOutcomes { get; set; } =
        Array.Empty<SelectListItem>();
}

public sealed class ResultListItemViewModel
{
    public int Id { get; set; }

    public string StudentCode { get; set; } = string.Empty;

    public string StudentName { get; set; } = string.Empty;

    public string ExamCode { get; set; } = string.Empty;

    public string ExamName { get; set; } = string.Empty;

    public string OutcomeCode { get; set; } = string.Empty;

    public string OutcomeName { get; set; } = string.Empty;

    public decimal Score { get; set; }

    public bool IsPassed { get; set; }

    public int AttemptNumber { get; set; }
}

public sealed class ResultFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn kỳ thi.")]
    [Display(Name = "Kỳ thi")]
    public int? ExamId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn chuẩn đầu ra.")]
    [Display(Name = "Chuẩn đầu ra")]
    public int? ExamOutcomeId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn sinh viên.")]
    [Display(Name = "Sinh viên")]
    public int? StudentId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm.")]
    [Range(typeof(decimal), "0", "10", ErrorMessage = "Điểm phải nằm trong khoảng từ 0 đến 10.")]
    [Display(Name = "Điểm")]
    public decimal? Score { get; set; }

    [BindNever]
    public IReadOnlyList<SelectListItem> Exams { get; set; } = Array.Empty<SelectListItem>();

    [BindNever]
    public IReadOnlyList<SelectListItem> ExamOutcomes { get; set; } =
        Array.Empty<SelectListItem>();

    [BindNever]
    public IReadOnlyList<SelectListItem> Students { get; set; } = Array.Empty<SelectListItem>();

    [BindNever]
    public string? SelectedExamName { get; set; }

    [BindNever]
    public int? NextAttemptNumber { get; set; }
}

public sealed class ResultDeleteViewModel
{
    public ResultListItemViewModel Result { get; set; } = null!;
}

public sealed class StudentResultLookupViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên.")]
    [StringLength(20, ErrorMessage = "Mã sinh viên không hợp lệ.")]
    [Display(Name = "Mã sinh viên")]
    public string StudentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập ngày sinh.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? DateOfBirth { get; set; }

    public bool HasSearched { get; set; }

    public string? StudentName { get; set; }

    public IReadOnlyList<PublicResultItemViewModel> Results { get; set; } =
        Array.Empty<PublicResultItemViewModel>();
}

public sealed class PublicResultItemViewModel
{
    public string ExamCode { get; set; } = string.Empty;

    public string ExamName { get; set; } = string.Empty;

    public DateTime ExamDate { get; set; }

    public string OutcomeCode { get; set; } = string.Empty;

    public string OutcomeName { get; set; } = string.Empty;

    public decimal Score { get; set; }

    public bool IsPassed { get; set; }

    public int AttemptNumber { get; set; }
}

public sealed class DashboardViewModel
{
    public int StudentCount { get; set; }

    public int LearningOutcomeCount { get; set; }

    public int ExamCount { get; set; }

    public int ResultCount { get; set; }

    public int PassedResultCount { get; set; }

    public IReadOnlyList<DashboardExamItemViewModel> RecentExams { get; set; } =
        Array.Empty<DashboardExamItemViewModel>();
}

public sealed class DashboardExamItemViewModel
{
    public string ExamCode { get; set; } = string.Empty;

    public string ExamName { get; set; } = string.Empty;

    public DateTime ExamDate { get; set; }

    public bool IsPublished { get; set; }

    public int ResultCount { get; set; }
}

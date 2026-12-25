using System.ComponentModel.DataAnnotations;
using BaiThiCdr.Models;

namespace BaiThiCdr.ViewModels;

public sealed class StudentIndexViewModel
{
    public string? SearchTerm { get; set; }

    public int PageNumber { get; set; }

    public int TotalPages { get; set; }

    public int TotalCount { get; set; }

    public IReadOnlyList<Student> Students { get; set; } = Array.Empty<Student>();
}

public sealed class StudentFormViewModel
{
    public int Id { get; set; }

    public string? StudentCode { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "Họ và tên không được vượt quá 100 ký tự.")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ngày sinh.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? DateOfBirth { get; set; }

    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(50, ErrorMessage = "Lớp không được vượt quá 50 ký tự.")]
    [Display(Name = "Lớp")]
    public string? ClassName { get; set; }

    [Display(Name = "Đang học")]
    public bool IsActive { get; set; } = true;
}

public sealed class StudentDeleteViewModel
{
    public Student Student { get; set; } = null!;

    public bool HasResults { get; set; }
}

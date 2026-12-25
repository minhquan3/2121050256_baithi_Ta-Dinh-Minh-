using System.Globalization;
using BaiThiCdr.Data;
using BaiThiCdr.Models;
using BaiThiCdr.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThiCdr.Controllers;

public class StudentsController : Controller
{
    private const int PageSize = 10;
    private const string StudentCodePrefix = "282105";

    private readonly ApplicationDbContext _context;
    private readonly ILogger<StudentsController> _logger;

    public StudentsController(ApplicationDbContext context, ILogger<StudentsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var studentsQuery = _context.Students.AsNoTracking();
        var searchTerm = q?.Trim();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            studentsQuery = studentsQuery.Where(student =>
                student.StudentCode.Contains(searchTerm) ||
                student.FullName.Contains(searchTerm) ||
                (student.ClassName != null && student.ClassName.Contains(searchTerm)));
        }

        var totalCount = await studentsQuery.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        var pageNumber = totalPages == 0 ? 1 : Math.Clamp(page, 1, totalPages);
        var students = await studentsQuery
            .OrderBy(student => student.StudentCode)
            .ThenBy(student => student.Id)
            .Skip((pageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewData["Title"] = "Quản lý sinh viên";
        return View(new StudentIndexViewModel
        {
            SearchTerm = searchTerm,
            PageNumber = pageNumber,
            TotalPages = totalPages,
            TotalCount = totalCount,
            Students = students
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm sinh viên";
        return View(new StudentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentFormViewModel model)
    {
        ValidateStudentForm(model);
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Thêm sinh viên";
            return View(model);
        }

        var studentCode = await GenerateNextStudentCodeAsync();
        if (studentCode is null)
        {
            TempData["ErrorMessage"] = "Đã hết dãy mã sinh viên 282105xxxx.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Students.AsNoTracking().AnyAsync(student => student.StudentCode == studentCode))
        {
            TempData["ErrorMessage"] = "Mã sinh viên tiếp theo đã tồn tại. Vui lòng thử lại.";
            return RedirectToAction(nameof(Create));
        }

        var student = new Student
        {
            StudentCode = studentCode,
            FullName = model.FullName.Trim(),
            DateOfBirth = model.DateOfBirth!.Value,
            Email = NormalizeOptionalValue(model.Email),
            ClassName = NormalizeOptionalValue(model.ClassName),
            IsActive = model.IsActive
        };

        _context.Students.Add(student);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _context.Entry(student).State = EntityState.Detached;
            _logger.LogError(exception, "Unable to save student with generated code {StudentCode}.", studentCode);
            TempData["ErrorMessage"] = "Không thể lưu sinh viên. Mã có thể vừa được cấp đồng thời hoặc cơ sở dữ liệu đang gặp sự cố. Vui lòng thử lại.";
            return RedirectToAction(nameof(Create));
        }

        TempData["SuccessMessage"] = $"Đã thêm sinh viên {student.FullName} với mã {student.StudentCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);
        if (student is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa thông tin sinh viên";
        return View(ToFormViewModel(student));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel model)
    {
        var student = await _context.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        model.Id = id;
        model.StudentCode = student.StudentCode;
        ValidateStudentForm(model);
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Sửa thông tin sinh viên";
            return View(model);
        }

        student.FullName = model.FullName.Trim();
        student.DateOfBirth = model.DateOfBirth!.Value;
        student.Email = NormalizeOptionalValue(model.Email);
        student.ClassName = NormalizeOptionalValue(model.ClassName);
        student.IsActive = model.IsActive;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to update student {StudentId}.", id);
            TempData["ErrorMessage"] = "Không thể cập nhật thông tin sinh viên. Vui lòng thử lại.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        TempData["SuccessMessage"] = $"Đã cập nhật thông tin sinh viên {student.StudentCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);
        if (student is null)
        {
            return NotFound();
        }

        var hasResults = await _context.OutcomeResults
            .AsNoTracking()
            .AnyAsync(result => result.StudentId == id);

        ViewData["Title"] = "Xóa sinh viên";
        return View(new StudentDeleteViewModel
        {
            Student = student,
            HasResults = hasResults
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy sinh viên cần xóa.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.OutcomeResults.AsNoTracking().AnyAsync(result => result.StudentId == id))
        {
            TempData["ErrorMessage"] = "Không thể xóa sinh viên vì sinh viên đã có kết quả thi.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.Students.Remove(student);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to delete student {StudentId}.", id);
            TempData["ErrorMessage"] = "Không thể xóa sinh viên. Sinh viên có thể đã có kết quả thi liên quan hoặc cơ sở dữ liệu đang gặp sự cố.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = $"Đã xóa sinh viên {student.StudentCode}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> GenerateNextStudentCodeAsync()
    {
        var existingCodes = await _context.Students
            .AsNoTracking()
            .Where(student =>
                student.StudentCode.StartsWith(StudentCodePrefix) &&
                student.StudentCode.Length == StudentCodePrefix.Length + 4)
            .Select(student => student.StudentCode)
            .ToListAsync();

        var lastSequence = existingCodes
            .Select(code => int.TryParse(
                code.AsSpan(StudentCodePrefix.Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var sequence) ? sequence : 0)
            .DefaultIfEmpty(0)
            .Max();

        if (lastSequence >= 9999)
        {
            return null;
        }

        return $"{StudentCodePrefix}{lastSequence + 1:0000}";
    }

    private void ValidateStudentForm(StudentFormViewModel model)
    {
        if (model.DateOfBirth.HasValue && model.DateOfBirth.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DateOfBirth), "Ngày sinh không được lớn hơn ngày hiện tại.");
        }
    }

    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static StudentFormViewModel ToFormViewModel(Student student)
    {
        return new StudentFormViewModel
        {
            Id = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            DateOfBirth = student.DateOfBirth,
            Email = student.Email,
            ClassName = student.ClassName,
            IsActive = student.IsActive
        };
    }
}

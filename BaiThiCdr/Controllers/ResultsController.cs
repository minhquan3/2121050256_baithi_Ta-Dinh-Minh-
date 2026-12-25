using BaiThiCdr.Data;
using BaiThiCdr.Models;
using BaiThiCdr.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BaiThiCdr.Controllers;

public class ResultsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ResultsController> _logger;

    public ResultsController(ApplicationDbContext context, ILogger<ResultsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? q, int? examId, int? learningOutcomeId)
    {
        var searchTerm = q?.Trim();
        var query = _context.OutcomeResults.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(result =>
                result.Student.StudentCode.Contains(searchTerm) ||
                result.Student.FullName.Contains(searchTerm) ||
                result.ExamOutcome.Exam.ExamCode.Contains(searchTerm) ||
                result.ExamOutcome.Exam.ExamName.Contains(searchTerm) ||
                result.ExamOutcome.LearningOutcome.OutcomeCode.Contains(searchTerm) ||
                result.ExamOutcome.LearningOutcome.OutcomeName.Contains(searchTerm));
        }

        if (examId.HasValue)
        {
            query = query.Where(result => result.ExamOutcome.ExamId == examId.Value);
        }

        if (learningOutcomeId.HasValue)
        {
            query = query.Where(result => result.ExamOutcome.LearningOutcomeId == learningOutcomeId.Value);
        }

        var results = await query
            .OrderByDescending(result => result.ExamOutcome.Exam.ExamDate)
            .ThenBy(result => result.Student.StudentCode)
            .ThenBy(result => result.ExamOutcome.LearningOutcome.OutcomeCode)
            .ThenBy(result => result.AttemptNumber)
            .Select(result => new ResultListItemViewModel
            {
                Id = result.Id,
                StudentCode = result.Student.StudentCode,
                StudentName = result.Student.FullName,
                ExamCode = result.ExamOutcome.Exam.ExamCode,
                ExamName = result.ExamOutcome.Exam.ExamName,
                OutcomeCode = result.ExamOutcome.LearningOutcome.OutcomeCode,
                OutcomeName = result.ExamOutcome.LearningOutcome.OutcomeName,
                Score = result.Score,
                IsPassed = result.IsPassed,
                AttemptNumber = result.AttemptNumber
            })
            .ToListAsync();

        var model = new ResultIndexViewModel
        {
            SearchTerm = searchTerm,
            ExamId = examId,
            LearningOutcomeId = learningOutcomeId,
            Results = results
        };
        await PopulateIndexFiltersAsync(model);

        ViewData["Title"] = "Quản lý kết quả thi";
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? examId)
    {
        if (examId.HasValue && !await _context.Exams.AsNoTracking().AnyAsync(exam => exam.Id == examId.Value))
        {
            TempData["ErrorMessage"] = "Không tìm thấy kỳ thi đã chọn.";
            examId = null;
        }

        var model = new ResultFormViewModel { ExamId = examId };
        await PopulateFormOptionsAsync(model);
        ViewData["Title"] = "Nhập kết quả thi";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ResultFormViewModel model)
    {
        await ValidateResultFormAsync(model);
        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(model);
            ViewData["Title"] = "Nhập kết quả thi";
            return View(model);
        }

        var examOutcome = await _context.ExamOutcomes
            .AsNoTracking()
            .Include(link => link.LearningOutcome)
            .FirstOrDefaultAsync(link =>
                link.Id == model.ExamOutcomeId!.Value &&
                link.ExamId == model.ExamId!.Value);
        if (examOutcome is null)
        {
            ModelState.AddModelError(nameof(model.ExamOutcomeId), "Chuẩn đầu ra không thuộc kỳ thi đã chọn.");
            await PopulateFormOptionsAsync(model);
            ViewData["Title"] = "Nhập kết quả thi";
            return View(model);
        }

        var nextAttempt = await GetNextAttemptNumberAsync(model.StudentId!.Value, examOutcome.Id);
        var passingScore = examOutcome.PassingScore ?? examOutcome.LearningOutcome.PassingScore;
        var result = new OutcomeResult
        {
            StudentId = model.StudentId.Value,
            ExamOutcomeId = examOutcome.Id,
            AttemptNumber = nextAttempt,
            Score = model.Score!.Value,
            IsPassed = model.Score.Value >= passingScore
        };

        _context.OutcomeResults.Add(result);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to create outcome result for student {StudentId} and exam outcome {ExamOutcomeId}.", result.StudentId, result.ExamOutcomeId);
            ModelState.AddModelError(string.Empty, "Không thể lưu kết quả. Có thể kết quả vừa được nhập đồng thời hoặc dữ liệu liên kết đã thay đổi.");
            TempData["ErrorMessage"] = "Lưu kết quả thi thất bại. Vui lòng kiểm tra dữ liệu và thử lại.";
            await PopulateFormOptionsAsync(model);
            ViewData["Title"] = "Nhập kết quả thi";
            return View(model);
        }

        TempData["SuccessMessage"] = $"Đã nhập kết quả lần thi thứ {result.AttemptNumber}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, int? examId)
    {
        var result = await _context.OutcomeResults
            .AsNoTracking()
            .Include(item => item.ExamOutcome)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (result is null)
        {
            return NotFound();
        }

        var selectedExamId = examId ?? result.ExamOutcome.ExamId;
        if (!await _context.Exams.AsNoTracking().AnyAsync(exam => exam.Id == selectedExamId))
        {
            TempData["ErrorMessage"] = "Không tìm thấy kỳ thi đã chọn.";
            selectedExamId = result.ExamOutcome.ExamId;
        }

        var model = new ResultFormViewModel
        {
            Id = id,
            ExamId = selectedExamId,
            ExamOutcomeId = selectedExamId == result.ExamOutcome.ExamId ? result.ExamOutcomeId : null,
            StudentId = result.StudentId,
            Score = result.Score,
            NextAttemptNumber = selectedExamId == result.ExamOutcome.ExamId
                ? result.AttemptNumber
                : null
        };
        await PopulateFormOptionsAsync(model);
        ViewData["Title"] = "Sửa kết quả thi";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ResultFormViewModel model)
    {
        var result = await _context.OutcomeResults
            .Include(item => item.ExamOutcome)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (result is null)
        {
            return NotFound();
        }

        model.Id = id;
        await ValidateResultFormAsync(model);
        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(model);
            ViewData["Title"] = "Sửa kết quả thi";
            return View(model);
        }

        var examOutcome = await _context.ExamOutcomes
            .AsNoTracking()
            .Include(link => link.LearningOutcome)
            .FirstOrDefaultAsync(link =>
                link.Id == model.ExamOutcomeId!.Value &&
                link.ExamId == model.ExamId!.Value);
        if (examOutcome is null)
        {
            ModelState.AddModelError(nameof(model.ExamOutcomeId), "Chuẩn đầu ra không thuộc kỳ thi đã chọn.");
            await PopulateFormOptionsAsync(model);
            ViewData["Title"] = "Sửa kết quả thi";
            return View(model);
        }

        var sameAttemptGroup =
            result.StudentId == model.StudentId!.Value &&
            result.ExamOutcomeId == examOutcome.Id;
        var attemptNumber = sameAttemptGroup
            ? result.AttemptNumber
            : await GetNextAttemptNumberAsync(model.StudentId.Value, examOutcome.Id, id);
        var passingScore = examOutcome.PassingScore ?? examOutcome.LearningOutcome.PassingScore;

        result.StudentId = model.StudentId.Value;
        result.ExamOutcomeId = examOutcome.Id;
        result.AttemptNumber = attemptNumber;
        result.Score = model.Score!.Value;
        result.IsPassed = model.Score.Value >= passingScore;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to update outcome result {ResultId}.", id);
            ModelState.AddModelError(string.Empty, "Không thể cập nhật kết quả. Vui lòng kiểm tra dữ liệu và thử lại.");
            TempData["ErrorMessage"] = "Cập nhật kết quả thi thất bại.";
            model.NextAttemptNumber = attemptNumber;
            await PopulateFormOptionsAsync(model);
            ViewData["Title"] = "Sửa kết quả thi";
            return View(model);
        }

        TempData["SuccessMessage"] = $"Đã cập nhật kết quả lần thi thứ {result.AttemptNumber}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _context.OutcomeResults
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new ResultListItemViewModel
            {
                Id = item.Id,
                StudentCode = item.Student.StudentCode,
                StudentName = item.Student.FullName,
                ExamCode = item.ExamOutcome.Exam.ExamCode,
                ExamName = item.ExamOutcome.Exam.ExamName,
                OutcomeCode = item.ExamOutcome.LearningOutcome.OutcomeCode,
                OutcomeName = item.ExamOutcome.LearningOutcome.OutcomeName,
                Score = item.Score,
                IsPassed = item.IsPassed,
                AttemptNumber = item.AttemptNumber
            })
            .FirstOrDefaultAsync();
        if (result is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Xóa kết quả thi";
        return View(new ResultDeleteViewModel { Result = result });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _context.OutcomeResults.FindAsync(id);
        if (result is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy kết quả cần xóa.";
            return RedirectToAction(nameof(Index));
        }

        _context.OutcomeResults.Remove(result);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to delete outcome result {ResultId}.", id);
            TempData["ErrorMessage"] = "Không thể xóa kết quả thi. Vui lòng thử lại.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Đã xóa kết quả thi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Lookup()
    {
        ViewData["Title"] = "Tra cứu kết quả sinh viên";
        return View(new StudentResultLookupViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lookup(StudentResultLookupViewModel model)
    {
        model.StudentCode = model.StudentCode?.Trim() ?? string.Empty;
        model.HasSearched = true;
        ViewData["Title"] = "Tra cứu kết quả sinh viên";
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var student = await _context.Students
            .AsNoTracking()
            .Where(item =>
                item.StudentCode == model.StudentCode &&
                item.DateOfBirth.Date == model.DateOfBirth!.Value.Date)
            .Select(item => new { item.Id, item.FullName })
            .FirstOrDefaultAsync();
        if (student is null)
        {
            ModelState.AddModelError(string.Empty, "Không tìm thấy thông tin phù hợp. Vui lòng kiểm tra mã sinh viên và ngày sinh.");
            return View(model);
        }

        model.StudentName = student.FullName;
        model.Results = await _context.OutcomeResults
            .AsNoTracking()
            .Where(result =>
                result.StudentId == student.Id &&
                result.ExamOutcome.Exam.IsPublished)
            .OrderByDescending(result => result.ExamOutcome.Exam.ExamDate)
            .ThenBy(result => result.ExamOutcome.LearningOutcome.OutcomeCode)
            .ThenBy(result => result.AttemptNumber)
            .Select(result => new PublicResultItemViewModel
            {
                ExamCode = result.ExamOutcome.Exam.ExamCode,
                ExamName = result.ExamOutcome.Exam.ExamName,
                ExamDate = result.ExamOutcome.Exam.ExamDate,
                OutcomeCode = result.ExamOutcome.LearningOutcome.OutcomeCode,
                OutcomeName = result.ExamOutcome.LearningOutcome.OutcomeName,
                Score = result.Score,
                IsPassed = result.IsPassed,
                AttemptNumber = result.AttemptNumber
            })
            .ToListAsync();

        return View(model);
    }

    private async Task ValidateResultFormAsync(ResultFormViewModel model)
    {
        if (model.ExamId.HasValue &&
            !await _context.Exams.AsNoTracking().AnyAsync(exam => exam.Id == model.ExamId.Value))
        {
            ModelState.AddModelError(nameof(model.ExamId), "Kỳ thi không tồn tại.");
        }

        if (model.StudentId.HasValue &&
            !await _context.Students.AsNoTracking().AnyAsync(student => student.Id == model.StudentId.Value))
        {
            ModelState.AddModelError(nameof(model.StudentId), "Sinh viên không tồn tại.");
        }
    }

    private async Task<int> GetNextAttemptNumberAsync(int studentId, int examOutcomeId, int? excludingResultId = null)
    {
        var query = _context.OutcomeResults
            .AsNoTracking()
            .Where(result => result.StudentId == studentId && result.ExamOutcomeId == examOutcomeId);
        if (excludingResultId.HasValue)
        {
            query = query.Where(result => result.Id != excludingResultId.Value);
        }

        var lastAttempt = await query
            .OrderByDescending(result => result.AttemptNumber)
            .Select(result => result.AttemptNumber)
            .FirstOrDefaultAsync();
        return lastAttempt + 1;
    }

    private async Task PopulateFormOptionsAsync(ResultFormViewModel model)
    {
        var exams = await _context.Exams
            .AsNoTracking()
            .OrderByDescending(exam => exam.ExamDate)
            .ThenBy(exam => exam.ExamCode)
            .Select(exam => new { exam.Id, exam.ExamCode, exam.ExamName })
            .ToListAsync();
        model.Exams = exams
            .Select(exam => new SelectListItem($"{exam.ExamCode} — {exam.ExamName}", exam.Id.ToString()))
            .ToList();
        model.SelectedExamName = exams
            .Where(exam => exam.Id == model.ExamId)
            .Select(exam => $"{exam.ExamCode} — {exam.ExamName}")
            .FirstOrDefault();

        var students = await _context.Students
            .AsNoTracking()
            .OrderBy(student => student.StudentCode)
            .Select(student => new { student.Id, student.StudentCode, student.FullName })
            .ToListAsync();
        model.Students = students
            .Select(student => new SelectListItem($"{student.StudentCode} — {student.FullName}", student.Id.ToString()))
            .ToList();

        if (!model.ExamId.HasValue)
        {
            model.ExamOutcomes = Array.Empty<SelectListItem>();
            return;
        }

        var examOutcomes = await _context.ExamOutcomes
            .AsNoTracking()
            .Where(link => link.ExamId == model.ExamId.Value)
            .OrderBy(link => link.LearningOutcome.OutcomeCode)
            .Select(link => new
            {
                link.Id,
                link.LearningOutcome.OutcomeCode,
                link.LearningOutcome.OutcomeName
            })
            .ToListAsync();
        model.ExamOutcomes = examOutcomes
            .Select(link => new SelectListItem($"{link.OutcomeCode} — {link.OutcomeName}", link.Id.ToString()))
            .ToList();
    }

    private async Task PopulateIndexFiltersAsync(ResultIndexViewModel model)
    {
        var exams = await _context.Exams
            .AsNoTracking()
            .OrderByDescending(exam => exam.ExamDate)
            .Select(exam => new { exam.Id, exam.ExamCode, exam.ExamName })
            .ToListAsync();
        model.Exams = exams
            .Select(exam => new SelectListItem($"{exam.ExamCode} — {exam.ExamName}", exam.Id.ToString()))
            .ToList();

        var outcomes = await _context.LearningOutcomes
            .AsNoTracking()
            .OrderBy(outcome => outcome.OutcomeCode)
            .Select(outcome => new { outcome.Id, outcome.OutcomeCode, outcome.OutcomeName })
            .ToListAsync();
        model.LearningOutcomes = outcomes
            .Select(outcome => new SelectListItem($"{outcome.OutcomeCode} — {outcome.OutcomeName}", outcome.Id.ToString()))
            .ToList();
    }
}

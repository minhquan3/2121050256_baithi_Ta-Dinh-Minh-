using BaiThiCdr.Data;
using BaiThiCdr.Models;
using BaiThiCdr.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThiCdr.Controllers;

public class ExamsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ExamsController> _logger;

    public ExamsController(ApplicationDbContext context, ILogger<ExamsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var searchTerm = q?.Trim();
        var query = _context.Exams
            .AsNoTracking()
            .Include(exam => exam.ExamOutcomes)
                .ThenInclude(examOutcome => examOutcome.LearningOutcome)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(exam =>
                exam.ExamCode.Contains(searchTerm) ||
                exam.ExamName.Contains(searchTerm));
        }

        var exams = await query
            .OrderByDescending(exam => exam.ExamDate)
            .ThenBy(exam => exam.ExamCode)
            .ToListAsync();

        ViewData["Title"] = "Quản lý kỳ thi";
        return View(new ExamIndexViewModel
        {
            SearchTerm = searchTerm,
            Exams = exams
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ExamFormViewModel();
        await PopulateLearningOutcomesAsync(model);
        ViewData["Title"] = "Thêm kỳ thi";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ExamFormViewModel model)
    {
        Normalize(model);
        var availableOutcomes = await _context.LearningOutcomes
            .AsNoTracking()
            .ToListAsync();
        ValidateSelectedOutcomes(model, availableOutcomes);
        if (!ModelState.IsValid)
        {
            await PopulateLearningOutcomesAsync(model);
            ViewData["Title"] = "Thêm kỳ thi";
            return View(model);
        }

        if (await _context.Exams.AsNoTracking()
                .AnyAsync(exam => exam.ExamCode == model.ExamCode))
        {
            ModelState.AddModelError(nameof(model.ExamCode), "Mã kỳ thi đã tồn tại.");
            TempData["ErrorMessage"] = "Không thể thêm kỳ thi vì mã đã được sử dụng.";
            await PopulateLearningOutcomesAsync(model);
            ViewData["Title"] = "Thêm kỳ thi";
            return View(model);
        }

        var exam = new Exam
        {
            ExamCode = model.ExamCode,
            ExamName = model.ExamName,
            ExamDate = model.ExamDate!.Value,
            Description = NormalizeOptionalValue(model.Description),
            IsPublished = model.IsPublished,
            ExamOutcomes = model.SelectedLearningOutcomeIds
                .Distinct()
                .Select(outcomeId => new ExamOutcome { LearningOutcomeId = outcomeId })
                .ToList()
        };

        _context.Exams.Add(exam);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to create exam {ExamCode}.", exam.ExamCode);
            ModelState.AddModelError(string.Empty, "Không thể lưu kỳ thi. Mã có thể vừa được sử dụng hoặc dữ liệu liên kết không còn hợp lệ.");
            TempData["ErrorMessage"] = "Lưu kỳ thi thất bại. Vui lòng kiểm tra thông tin và thử lại.";
            await PopulateLearningOutcomesAsync(model);
            ViewData["Title"] = "Thêm kỳ thi";
            return View(model);
        }

        TempData["SuccessMessage"] = $"Đã thêm kỳ thi {exam.ExamCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var exam = await _context.Exams
            .AsNoTracking()
            .Include(item => item.ExamOutcomes)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (exam is null)
        {
            return NotFound();
        }

        var lockedOutcomeIds = await GetOutcomeIdsWithResultsAsync(id);
        var model = ToFormViewModel(exam);
        await PopulateLearningOutcomesAsync(model, lockedOutcomeIds);
        ViewData["Title"] = "Sửa kỳ thi";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ExamFormViewModel model)
    {
        var exam = await _context.Exams.FindAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        model.Id = id;
        Normalize(model);
        var availableOutcomes = await _context.LearningOutcomes
            .AsNoTracking()
            .ToListAsync();
        var currentLinks = await _context.ExamOutcomes
            .AsNoTracking()
            .Where(examOutcome => examOutcome.ExamId == id)
            .Select(examOutcome => new
            {
                examOutcome.LearningOutcomeId,
                HasResults = examOutcome.OutcomeResults.Any()
            })
            .ToListAsync();
        var lockedOutcomeIds = currentLinks
            .Where(link => link.HasResults)
            .Select(link => link.LearningOutcomeId)
            .ToHashSet();

        ValidateSelectedOutcomes(model, availableOutcomes);
        var selectedOutcomeIds = model.SelectedLearningOutcomeIds.Distinct().ToHashSet();
        var removedOutcomeIdsWithResults = lockedOutcomeIds.Except(selectedOutcomeIds).ToArray();
        if (removedOutcomeIdsWithResults.Length > 0)
        {
            ModelState.AddModelError(
                nameof(model.SelectedLearningOutcomeIds),
                "Không thể gỡ chuẩn đầu ra đã có kết quả thi khỏi kỳ thi.");
        }

        if (!ModelState.IsValid)
        {
            model.SelectedLearningOutcomeIds = selectedOutcomeIds
                .Union(lockedOutcomeIds)
                .ToList();
            await PopulateLearningOutcomesAsync(model, lockedOutcomeIds);
            ViewData["Title"] = "Sửa kỳ thi";
            return View(model);
        }

        if (await _context.Exams.AsNoTracking()
                .AnyAsync(item => item.Id != id && item.ExamCode == model.ExamCode))
        {
            ModelState.AddModelError(nameof(model.ExamCode), "Mã kỳ thi đã tồn tại.");
            TempData["ErrorMessage"] = "Không thể cập nhật vì mã kỳ thi đã được sử dụng.";
            await PopulateLearningOutcomesAsync(model, lockedOutcomeIds);
            ViewData["Title"] = "Sửa kỳ thi";
            return View(model);
        }

        exam.ExamCode = model.ExamCode;
        exam.ExamName = model.ExamName;
        exam.ExamDate = model.ExamDate!.Value;
        exam.Description = NormalizeOptionalValue(model.Description);
        exam.IsPublished = model.IsPublished;

        var existingLinks = await _context.ExamOutcomes
            .Where(examOutcome => examOutcome.ExamId == id)
            .ToListAsync();
        var existingOutcomeIds = existingLinks
            .Select(examOutcome => examOutcome.LearningOutcomeId)
            .ToHashSet();

        _context.ExamOutcomes.RemoveRange(
            existingLinks.Where(examOutcome => !selectedOutcomeIds.Contains(examOutcome.LearningOutcomeId)));

        foreach (var outcomeId in selectedOutcomeIds.Except(existingOutcomeIds))
        {
            _context.ExamOutcomes.Add(new ExamOutcome
            {
                ExamId = id,
                LearningOutcomeId = outcomeId
            });
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to update exam {ExamId}.", id);
            ModelState.AddModelError(string.Empty, "Không thể lưu thay đổi. Vui lòng kiểm tra mã kỳ thi và các chuẩn đầu ra đã chọn.");
            TempData["ErrorMessage"] = "Cập nhật kỳ thi thất bại. Vui lòng thử lại.";
            model.SelectedLearningOutcomeIds = selectedOutcomeIds.ToList();
            await PopulateLearningOutcomesAsync(model, lockedOutcomeIds);
            ViewData["Title"] = "Sửa kỳ thi";
            return View(model);
        }

        TempData["SuccessMessage"] = $"Đã cập nhật kỳ thi {exam.ExamCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublication(int id, string? q)
    {
        var exam = await _context.Exams.FindAsync(id);
        if (exam is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy kỳ thi cần cập nhật trạng thái.";
            return RedirectToAction(nameof(Index), new { q });
        }

        exam.IsPublished = !exam.IsPublished;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to change publication status for exam {ExamId}.", id);
            TempData["ErrorMessage"] = "Không thể cập nhật trạng thái công bố kỳ thi.";
            return RedirectToAction(nameof(Index), new { q });
        }

        TempData["SuccessMessage"] = exam.IsPublished
            ? $"Đã công bố kỳ thi {exam.ExamCode}."
            : $"Đã ngừng công bố kỳ thi {exam.ExamCode}.";
        return RedirectToAction(nameof(Index), new { q });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var exam = await _context.Exams
            .AsNoTracking()
            .Include(item => item.ExamOutcomes)
                .ThenInclude(examOutcome => examOutcome.LearningOutcome)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (exam is null)
        {
            return NotFound();
        }

        var hasResults = await _context.OutcomeResults
            .AsNoTracking()
            .AnyAsync(result => result.ExamOutcome.ExamId == id);

        ViewData["Title"] = "Xóa kỳ thi";
        return View(new ExamDeleteViewModel
        {
            Exam = exam,
            HasResults = hasResults
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var exam = await _context.Exams
            .Include(item => item.ExamOutcomes)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (exam is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy kỳ thi cần xóa.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.OutcomeResults.AsNoTracking()
                .AnyAsync(result => result.ExamOutcome.ExamId == id))
        {
            TempData["ErrorMessage"] = "Không thể xóa kỳ thi đã có kết quả thi.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.ExamOutcomes.RemoveRange(exam.ExamOutcomes);
        _context.Exams.Remove(exam);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to delete exam {ExamId}.", id);
            TempData["ErrorMessage"] = "Không thể xóa kỳ thi. Kỳ thi có thể đã phát sinh kết quả hoặc cơ sở dữ liệu đang gặp sự cố.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = $"Đã xóa kỳ thi {exam.ExamCode}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLearningOutcomesAsync(
        ExamFormViewModel model,
        IReadOnlySet<int>? lockedOutcomeIds = null)
    {
        var outcomes = await _context.LearningOutcomes
            .AsNoTracking()
            .OrderBy(outcome => outcome.OutcomeCode)
            .ToListAsync();

        model.AvailableLearningOutcomes = outcomes
            .Select(outcome => new LearningOutcomeOptionViewModel
            {
                Id = outcome.Id,
                OutcomeCode = outcome.OutcomeCode,
                OutcomeName = outcome.OutcomeName,
                PassingScore = outcome.PassingScore,
                IsLockedByResults = lockedOutcomeIds?.Contains(outcome.Id) ?? false
            })
            .ToList();
    }

    private async Task<HashSet<int>> GetOutcomeIdsWithResultsAsync(int examId)
    {
        return (await _context.ExamOutcomes
                .AsNoTracking()
                .Where(examOutcome => examOutcome.ExamId == examId && examOutcome.OutcomeResults.Any())
                .Select(examOutcome => examOutcome.LearningOutcomeId)
                .ToListAsync())
            .ToHashSet();
    }

    private void ValidateSelectedOutcomes(
        ExamFormViewModel model,
        IReadOnlyCollection<LearningOutcome> availableOutcomes)
    {
        model.SelectedLearningOutcomeIds ??= [];
        model.SelectedLearningOutcomeIds = model.SelectedLearningOutcomeIds.Distinct().ToList();
        var availableIds = availableOutcomes.Select(outcome => outcome.Id).ToHashSet();
        if (model.SelectedLearningOutcomeIds.Any(id => !availableIds.Contains(id)))
        {
            ModelState.AddModelError(
                nameof(model.SelectedLearningOutcomeIds),
                "Danh sách chuẩn đầu ra đã thay đổi. Vui lòng tải lại trang và chọn lại.");
        }
    }

    private static void Normalize(ExamFormViewModel model)
    {
        model.ExamCode = model.ExamCode?.Trim() ?? string.Empty;
        model.ExamName = model.ExamName?.Trim() ?? string.Empty;
        model.Description = NormalizeOptionalValue(model.Description);
    }

    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static ExamFormViewModel ToFormViewModel(Exam exam)
    {
        return new ExamFormViewModel
        {
            Id = exam.Id,
            ExamCode = exam.ExamCode,
            ExamName = exam.ExamName,
            ExamDate = exam.ExamDate,
            Description = exam.Description,
            IsPublished = exam.IsPublished,
            SelectedLearningOutcomeIds = exam.ExamOutcomes
                .Select(examOutcome => examOutcome.LearningOutcomeId)
                .ToList()
        };
    }
}

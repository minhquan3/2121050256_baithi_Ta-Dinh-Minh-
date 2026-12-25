using BaiThiCdr.Data;
using BaiThiCdr.Models;
using BaiThiCdr.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThiCdr.Controllers;

public class LearningOutcomesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LearningOutcomesController> _logger;

    public LearningOutcomesController(
        ApplicationDbContext context,
        ILogger<LearningOutcomesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var searchTerm = q?.Trim();
        var query = _context.LearningOutcomes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(outcome =>
                outcome.OutcomeCode.Contains(searchTerm) ||
                outcome.OutcomeName.Contains(searchTerm));
        }

        var outcomes = await query
            .OrderBy(outcome => outcome.OutcomeCode)
            .ThenBy(outcome => outcome.Id)
            .ToListAsync();

        ViewData["Title"] = "Quản lý chuẩn đầu ra";
        return View(new LearningOutcomeIndexViewModel
        {
            SearchTerm = searchTerm,
            LearningOutcomes = outcomes
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm chuẩn đầu ra";
        return View(new LearningOutcomeFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LearningOutcomeFormViewModel model)
    {
        Normalize(model);
        ViewData["Title"] = "Thêm chuẩn đầu ra";
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _context.LearningOutcomes.AsNoTracking()
                .AnyAsync(outcome => outcome.OutcomeCode == model.OutcomeCode))
        {
            ModelState.AddModelError(nameof(model.OutcomeCode), "Mã chuẩn đầu ra đã tồn tại.");
            TempData["ErrorMessage"] = "Không thể thêm chuẩn đầu ra vì mã đã được sử dụng.";
            return View(model);
        }

        var outcome = new LearningOutcome
        {
            OutcomeCode = model.OutcomeCode,
            OutcomeName = model.OutcomeName,
            Description = NormalizeOptionalValue(model.Description),
            PassingScore = model.PassingScore!.Value
        };

        _context.LearningOutcomes.Add(outcome);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to create learning outcome {OutcomeCode}.", outcome.OutcomeCode);
            ModelState.AddModelError(string.Empty, "Không thể lưu chuẩn đầu ra. Mã có thể vừa được sử dụng hoặc cơ sở dữ liệu đang gặp sự cố.");
            TempData["ErrorMessage"] = "Lưu chuẩn đầu ra thất bại. Vui lòng kiểm tra thông tin và thử lại.";
            return View(model);
        }

        TempData["SuccessMessage"] = $"Đã thêm chuẩn đầu ra {outcome.OutcomeCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var outcome = await _context.LearningOutcomes
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);
        if (outcome is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa chuẩn đầu ra";
        return View(ToFormViewModel(outcome));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LearningOutcomeFormViewModel model)
    {
        var outcome = await _context.LearningOutcomes.FindAsync(id);
        if (outcome is null)
        {
            return NotFound();
        }

        model.Id = id;
        Normalize(model);
        ViewData["Title"] = "Sửa chuẩn đầu ra";
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _context.LearningOutcomes.AsNoTracking()
                .AnyAsync(item => item.Id != id && item.OutcomeCode == model.OutcomeCode))
        {
            ModelState.AddModelError(nameof(model.OutcomeCode), "Mã chuẩn đầu ra đã tồn tại.");
            TempData["ErrorMessage"] = "Không thể cập nhật vì mã chuẩn đầu ra đã được sử dụng.";
            return View(model);
        }

        outcome.OutcomeCode = model.OutcomeCode;
        outcome.OutcomeName = model.OutcomeName;
        outcome.Description = NormalizeOptionalValue(model.Description);
        outcome.PassingScore = model.PassingScore!.Value;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to update learning outcome {LearningOutcomeId}.", id);
            ModelState.AddModelError(string.Empty, "Không thể lưu thay đổi. Mã có thể vừa được sử dụng hoặc cơ sở dữ liệu đang gặp sự cố.");
            TempData["ErrorMessage"] = "Cập nhật chuẩn đầu ra thất bại. Vui lòng thử lại.";
            return View(model);
        }

        TempData["SuccessMessage"] = $"Đã cập nhật chuẩn đầu ra {outcome.OutcomeCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var outcome = await _context.LearningOutcomes
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);
        if (outcome is null)
        {
            return NotFound();
        }

        var isUsedByExam = await _context.ExamOutcomes
            .AsNoTracking()
            .AnyAsync(examOutcome => examOutcome.LearningOutcomeId == id);

        ViewData["Title"] = "Xóa chuẩn đầu ra";
        return View(new LearningOutcomeDeleteViewModel
        {
            LearningOutcome = outcome,
            IsUsedByExam = isUsedByExam
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var outcome = await _context.LearningOutcomes.FindAsync(id);
        if (outcome is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy chuẩn đầu ra cần xóa.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.ExamOutcomes.AsNoTracking()
                .AnyAsync(examOutcome => examOutcome.LearningOutcomeId == id))
        {
            TempData["ErrorMessage"] = "Không thể xóa chuẩn đầu ra đã được sử dụng trong kỳ thi.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.LearningOutcomes.Remove(outcome);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Unable to delete learning outcome {LearningOutcomeId}.", id);
            TempData["ErrorMessage"] = "Không thể xóa chuẩn đầu ra. Chuẩn đầu ra có thể đã được thêm vào kỳ thi hoặc cơ sở dữ liệu đang gặp sự cố.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = $"Đã xóa chuẩn đầu ra {outcome.OutcomeCode}.";
        return RedirectToAction(nameof(Index));
    }

    private static void Normalize(LearningOutcomeFormViewModel model)
    {
        model.OutcomeCode = model.OutcomeCode?.Trim() ?? string.Empty;
        model.OutcomeName = model.OutcomeName?.Trim() ?? string.Empty;
        model.Description = NormalizeOptionalValue(model.Description);
    }

    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static LearningOutcomeFormViewModel ToFormViewModel(LearningOutcome outcome)
    {
        return new LearningOutcomeFormViewModel
        {
            Id = outcome.Id,
            OutcomeCode = outcome.OutcomeCode,
            OutcomeName = outcome.OutcomeName,
            Description = outcome.Description,
            PassingScore = outcome.PassingScore
        };
    }
}

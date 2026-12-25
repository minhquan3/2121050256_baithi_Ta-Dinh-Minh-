using System.Diagnostics;
using BaiThiCdr.Data;
using Microsoft.AspNetCore.Mvc;
using BaiThiCdr.Models;
using BaiThiCdr.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BaiThiCdr.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var recentExams = await _context.Exams
            .AsNoTracking()
            .OrderByDescending(exam => exam.ExamDate)
            .ThenBy(exam => exam.ExamCode)
            .Take(4)
            .ToListAsync();
        var recentExamIds = recentExams.Select(exam => exam.Id).ToArray();
        var resultCounts = recentExamIds.Length == 0
            ? new Dictionary<int, int>()
            : await _context.OutcomeResults
                .AsNoTracking()
                .Where(result => recentExamIds.Contains(result.ExamOutcome.ExamId))
                .GroupBy(result => result.ExamOutcome.ExamId)
                .Select(group => new { ExamId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.ExamId, group => group.Count);

        var model = new DashboardViewModel
        {
            StudentCount = await _context.Students.AsNoTracking().CountAsync(),
            LearningOutcomeCount = await _context.LearningOutcomes.AsNoTracking().CountAsync(),
            ExamCount = await _context.Exams.AsNoTracking().CountAsync(),
            ResultCount = await _context.OutcomeResults.AsNoTracking().CountAsync(),
            PassedResultCount = await _context.OutcomeResults.AsNoTracking().CountAsync(result => result.IsPassed),
            RecentExams = recentExams.Select(exam => new DashboardExamItemViewModel
            {
                ExamCode = exam.ExamCode,
                ExamName = exam.ExamName,
                ExamDate = exam.ExamDate,
                IsPublished = exam.IsPublished,
                ResultCount = resultCounts.GetValueOrDefault(exam.Id)
            }).ToList()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

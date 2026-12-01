using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;
namespace TheLearningParadise.Controllers;

[Authorize]
public class AssessmentController : Controller
{
    private readonly AppDbContext db;
    public AssessmentController(AppDbContext db) => this.db = db;

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index(string? search, string? category)
    {
        var withQuestions = db.Resources.Where(x => x.IsPublished && db.AssessmentQuestions.Any(q => q.ResourceId == x.Id));
        var categories = await withQuestions.Select(x => x.Category).Distinct().OrderBy(x => x).ToListAsync();

        var query = withQuestions;
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Title.Contains(search) || x.Category.Contains(search));
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category == category);
        var resources = await query.OrderBy(x => x.Category).ThenBy(x => x.Title).ToListAsync();

        var ids = resources.Select(r => r.Id).ToList();
        var counts = await db.AssessmentQuestions.Where(q => ids.Contains(q.ResourceId))
            .GroupBy(q => q.ResourceId).Select(g => new { ResourceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ResourceId, x => x.Count);

        var uid = UserId();
        var attempts = await db.AssessmentAttempts.Where(a => a.UserId == uid).ToListAsync();
        var best = attempts.GroupBy(a => a.ResourceId)
            .ToDictionary(g => g.Key, g => g.Max(a => a.Total == 0 ? 0 : (int)Math.Round(a.Score * 100.0 / a.Total)));

        ViewBag.QuestionCounts = counts;
        ViewBag.BestScores = best;
        ViewBag.Categories = categories;
        ViewBag.Search = search ?? string.Empty;
        ViewBag.Category = category ?? string.Empty;
        return View(resources);
    }

    public async Task<IActionResult> Take(int id)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (resource == null) return NotFound();
        var questions = await db.AssessmentQuestions.Where(x => x.ResourceId == id).OrderBy(x => x.Id).ToListAsync();
        if (questions.Count == 0)
        {
            TempData["Error"] = "This course does not have a self-assessment yet.";
            return RedirectToAction(nameof(Index));
        }
        ViewBag.Questions = questions;
        return View(resource);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int resourceId, Dictionary<int, string>? answers)
    {
        answers ??= new Dictionary<int, string>();
        var questions = await db.AssessmentQuestions.Where(x => x.ResourceId == resourceId).OrderBy(x => x.Id).ToListAsync();
        var resource = await db.Resources.FindAsync(resourceId);
        if (resource == null || questions.Count == 0) return NotFound();

        var score = questions.Count(q => answers.TryGetValue(q.Id, out var a) && a == q.CorrectAnswer);
        db.AssessmentAttempts.Add(new AssessmentAttempt { UserId = UserId(), ResourceId = resourceId, Score = score, Total = questions.Count });
        // The assessment is feedback, not a shortcut around the learning path: a course reaches 100% only
        // after the five modules and required media activities have actually been completed.
        await db.SaveChangesAsync();

        ViewBag.Questions = questions;
        ViewBag.Answers = answers;
        return View("Result", new AssessmentResultViewModel { Resource = resource, Score = score, Total = questions.Count });
    }
}

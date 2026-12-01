using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Models;
namespace TheLearningParadise.Data;

/// <summary>
/// Tops up every course with its questions from <see cref="AssessmentBank"/>. Questions that already exist
/// (same course and same wording) are left alone, so this is safe to run on every start.
/// </summary>
public static class AssessmentSeeder
{
    public static async Task EnsureAsync(AppDbContext db)
    {
        var courses = await db.Resources.Select(x => new { x.Id, x.Title }).ToListAsync();
        var existing = await db.AssessmentQuestions.Select(q => new { q.ResourceId, q.Question }).ToListAsync();
        var have = new HashSet<string>(existing.Select(e => e.ResourceId + "|" + e.Question));
        var toAdd = new List<AssessmentQuestion>();

        foreach (var course in courses)
        {
            foreach (var topic in AssessmentBank.TopicsFor(course.Title))
            {
                foreach (var item in AssessmentBank.Topics[topic])
                {
                    if (!have.Add(course.Id + "|" + item.Question)) continue;
                    toAdd.Add(new AssessmentQuestion
                    {
                        ResourceId = course.Id,
                        Question = item.Question,
                        OptionA = item.A,
                        OptionB = item.B,
                        OptionC = item.C,
                        OptionD = item.D,
                        CorrectAnswer = item.Answer,
                        Explanation = item.Explanation
                    });
                }
            }
        }

        if (toAdd.Count > 0)
        {
            db.AssessmentQuestions.AddRange(toAdd);
            await db.SaveChangesAsync();
        }
    }
}

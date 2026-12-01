using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;

namespace TheLearningParadise.Controllers;

public class LabController : Controller
{
    private readonly AppDbContext db;
    public LabController(AppDbContext db)=>this.db=db;

    public async Task<IActionResult> Index() =>
        View(await db.VirtualLabs.Where(x=>x.IsPublished).OrderBy(x=>x.Technology).ThenBy(x=>x.Title).ToListAsync());

    [Authorize]
    public async Task<IActionResult> Workspace(int id)
    {
        var lab=await db.VirtualLabs.FirstOrDefaultAsync(x=>x.Id==id&&x.IsPublished);
        if(lab==null)return NotFound();
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var attempt=await db.LabAttempts.Where(x=>x.UserId==uid&&x.VirtualLabId==id).OrderByDescending(x=>x.StartedAt).FirstOrDefaultAsync();
        return View(new LabWorkspaceViewModel { Lab=lab, Code=string.IsNullOrWhiteSpace(attempt?.Code)?lab.StarterCode:attempt!.Code, Completed=attempt?.Completed??false });
    }

    [Authorize,HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id,string code,bool complete=false)
    {
        var lab=await db.VirtualLabs.FindAsync(id); if(lab==null)return NotFound();
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var safeCode = code ?? string.Empty;
        var attempt = await db.LabAttempts
            .Where(x => x.UserId == uid && x.VirtualLabId == id)
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync();

        if (attempt == null)
        {
            attempt = new LabAttempt { UserId = uid, VirtualLabId = id, Code = safeCode };
            db.LabAttempts.Add(attempt);
        }
        else
        {
            attempt.Code = safeCode;
        }

        if (complete)
        {
            attempt.Completed = true;
            attempt.CompletedAt ??= DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        TempData["Success"]=complete?"Lab completed and saved.":"Lab progress saved.";
        return RedirectToAction(nameof(Workspace),new{id});
    }
}

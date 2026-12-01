using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
namespace TheLearningParadise.Controllers;
public class ResourcesController : Controller
{
 private readonly AppDbContext db; public ResourcesController(AppDbContext db)=>this.db=db;
 public async Task<IActionResult> Index(string? search,string? category){var q=db.Resources.Where(x=>x.IsPublished).AsQueryable();if(!string.IsNullOrWhiteSpace(search))q=q.Where(x=>x.Title.Contains(search)||x.Description.Contains(search));if(!string.IsNullOrWhiteSpace(category))q=q.Where(x=>x.Category==category);ViewBag.Categories=await db.Resources.Where(x=>x.IsPublished).Select(x=>x.Category).Distinct().OrderBy(x=>x).ToListAsync();
  // Courses the signed-in student has already bought are marked "PURCHASED" on the cards.
  var owned=new List<int>();
  if(User.Identity?.IsAuthenticated==true&&int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var ownerId))
    owned=await db.CoursePayments.Where(x=>x.UserId==ownerId&&x.Status=="Verified").Select(x=>x.ResourceId).Distinct().ToListAsync();
  ViewBag.OwnedIds=owned;
  return View(await q.OrderBy(x=>x.Category).ThenBy(x=>x.Title).ToListAsync());}
 public async Task<IActionResult> Details(int id){var r=await db.Resources.FirstOrDefaultAsync(x=>x.Id==id&&x.IsPublished);if(r==null)return NotFound();var hasAccess=r.Price<=0;if(User.Identity?.IsAuthenticated==true&&(User.IsInRole("Student")||User.IsInRole("Admin")||User.IsInRole("Instructor"))){var uid=int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);hasAccess=hasAccess||User.IsInRole("Admin")||User.IsInRole("Instructor")||await db.CoursePayments.AnyAsync(x=>x.UserId==uid&&x.ResourceId==id&&x.Status=="Verified");ViewBag.Completed=await db.Progress.AnyAsync(x=>x.UserId==uid&&x.ResourceId==id&&x.Completed);}ViewBag.HasCourseAccess=hasAccess;return View(r);}
 [Authorize(Roles="Admin,Instructor")] public IActionResult Create()=>View(new TheLearningParadise.Models.Resource());
 [Authorize(Roles="Admin,Instructor"),HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Create(TheLearningParadise.Models.Resource resource){if(!ModelState.IsValid)return View(resource);resource.CreatedById=int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);db.Resources.Add(resource);await db.SaveChangesAsync();TempData["Success"]="Resource created successfully.";return RedirectToAction("Index","Admin");}
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
namespace TheLearningParadise.Controllers;
public class HomeController : Controller
{
 private readonly AppDbContext db; public HomeController(AppDbContext db)=>this.db=db;
 public async Task<IActionResult> Index(){
   var resources=await db.Resources.Where(x=>x.IsPublished).OrderByDescending(x=>x.CreatedAt).ToListAsync();
   ViewBag.Featured=resources.Take(3).ToList();
   ViewBag.ResourceCount=resources.Count;
   ViewBag.CategoryCount=resources.Select(x=>x.Category).Distinct().Count();
   ViewBag.AssessmentCount=await db.AssessmentQuestions.Select(x=>x.ResourceId).Distinct().CountAsync();
   ViewBag.CommunityCount=await db.ForumPosts.CountAsync();
   ViewBag.Categories=resources.GroupBy(x=>x.Category).Select(g=>new {Name=g.Key,Count=g.Count()}).OrderByDescending(x=>x.Count).Take(6).ToList();
   return View();
 }
 public IActionResult About()=>View();
}

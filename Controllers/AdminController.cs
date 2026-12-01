using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;
using TheLearningParadise.Services;
namespace TheLearningParadise.Controllers;
[Authorize(Roles="Admin,Instructor")]
public class AdminController : Controller
{
 private readonly AppDbContext db;
 private readonly IWebHostEnvironment env;
 public AdminController(AppDbContext db, IWebHostEnvironment env){this.db=db;this.env=env;}
 private string WebRoot()=>string.IsNullOrWhiteSpace(env.WebRootPath)?Path.Combine(env.ContentRootPath,"wwwroot"):env.WebRootPath;
 private static string? CleanText(string? value,int max){value=value?.Trim();if(string.IsNullOrEmpty(value))return null;return value.Length<=max?value:value.Substring(0,max);}

 // ---- Bank QR and payment details shown to students after they press "Pay"
 [Authorize(Roles="Admin")]
 public async Task<IActionResult> PaymentSettings()
 {
   var settings=await db.PaymentSettings.OrderBy(x=>x.Id).FirstOrDefaultAsync();
   if(settings==null){settings=new TheLearningParadise.Models.PaymentSettings();db.PaymentSettings.Add(settings);await db.SaveChangesAsync();}
   return View(settings);
 }

 [Authorize(Roles="Admin"),HttpPost,ValidateAntiForgeryToken,RequestSizeLimit(7*1024*1024)]
 public async Task<IActionResult> SavePaymentSettings(string? bankName,string? accountName,string? accountNumber,string? instructions,IFormFile? qrImage,bool removeQr=false)
 {
   var settings=await db.PaymentSettings.OrderBy(x=>x.Id).FirstOrDefaultAsync();
   if(settings==null){settings=new TheLearningParadise.Models.PaymentSettings();db.PaymentSettings.Add(settings);}
   settings.BankName=CleanText(bankName,120);
   settings.AccountName=CleanText(accountName,120);
   settings.AccountNumber=CleanText(accountNumber,60);
   settings.Instructions=CleanText(instructions,800);

   if(qrImage!=null&&qrImage.Length>0)
   {
     var saved=await ImageUpload.SaveAsync(qrImage,WebRoot(),"qr","bank-qr",5*1024*1024);
     if(saved.Url==null){TempData["Error"]=saved.Error??"The QR image could not be saved.";return RedirectToAction(nameof(PaymentSettings));}
     ImageUpload.DeleteLocal(settings.QrImageUrl,WebRoot(),"qr");
     settings.QrImageUrl=saved.Url;
   }
   else if(removeQr)
   {
     ImageUpload.DeleteLocal(settings.QrImageUrl,WebRoot(),"qr");
     settings.QrImageUrl=null;
   }

   settings.UpdatedAt=DateTime.UtcNow;
   await db.SaveChangesAsync();
   TempData["Success"]="Payment settings saved.";
   return RedirectToAction(nameof(PaymentSettings));
 }
 public async Task<IActionResult> Payments()
 {
   return View(await db.CoursePayments.Include(x=>x.User).Include(x=>x.Resource)
      .OrderBy(x=>x.Status=="Pending"?0:1).ThenByDescending(x=>x.CreatedAt).ToListAsync());
 }
 [Authorize(Roles="Admin"),HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> VerifyPayment(int id, string decision, string? note)
 {
   var payment=await db.CoursePayments.FindAsync(id);
   if(payment==null)return NotFound();
   if(decision=="Verify"){payment.Status="Verified";payment.PaidAt=DateTime.UtcNow;payment.VerifiedAt=DateTime.UtcNow;payment.VerifiedById=int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);}
   else {payment.Status="Rejected";payment.AdminNote=note;}
   await db.SaveChangesAsync();
   var course = await db.Resources.FindAsync(payment.ResourceId);
   db.Notifications.Add(new Notification { UserId = payment.UserId, Title = decision=="Verify" ? "Course payment verified" : "Payment needs attention", Message = decision=="Verify" ? $"Your payment for {course?.Title ?? "your course"} has been verified. The full course is now unlocked." : $"Your payment for {course?.Title ?? "your course"} was not approved. {note}", Type = decision=="Verify" ? "Success" : "Warning", LinkUrl = Url.Action("Index", "Student") });
   await db.SaveChangesAsync();
   TempData["Success"]=decision=="Verify"?"Payment verified and course access enabled.":"Payment rejected.";
   return RedirectToAction(nameof(Payments));
 }
 public async Task<IActionResult> Index(){ViewBag.Users=await db.Users.CountAsync();ViewBag.Resources=await db.Resources.CountAsync();ViewBag.Completed=await db.Progress.CountAsync(x=>x.Completed);ViewBag.Labs=await db.VirtualLabs.CountAsync(x=>x.IsPublished);ViewBag.PendingPayments=await db.CoursePayments.CountAsync(x=>x.Status=="Pending");ViewBag.Assessments=await db.AssessmentQuestions.Select(x=>x.ResourceId).Distinct().CountAsync();return View(await db.Resources.OrderByDescending(x=>x.CreatedAt).ToListAsync());}
 [Authorize(Roles="Admin")] public async Task<IActionResult> Users(){return View(await db.Users.OrderByDescending(x=>x.CreatedAt).ToListAsync());}
 [Authorize(Roles="Admin")] public async Task<IActionResult> EditUser(int id){
   var u=await db.Users.FindAsync(id);
   if(u==null)return NotFound();
   if(string.Equals(u.Role,"Admin",StringComparison.OrdinalIgnoreCase))
   {
     TempData["Error"]="Admin accounts are protected and cannot be edited.";
     return RedirectToAction(nameof(Users));
   }
   return View(u);
 }
 [Authorize(Roles="Admin"),HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> EditUser(User model){
   var u=await db.Users.FindAsync(model.Id);
   if(u==null)return NotFound();
   // Never allow an Admin account to be edited, disabled, deleted, or have its role changed.
   if(string.Equals(u.Role,"Admin",StringComparison.OrdinalIgnoreCase))
   {
     TempData["Error"]="Admin accounts are protected and cannot be edited.";
     return RedirectToAction(nameof(Users));
   }
   if(string.Equals(model.Role,"Admin",StringComparison.OrdinalIgnoreCase))
   {
     ModelState.AddModelError("Role","Admin role cannot be assigned from Manage Users.");
   }
   if(string.IsNullOrWhiteSpace(model.FullName)||string.IsNullOrWhiteSpace(model.Email))
   {
     ModelState.AddModelError("","Name and email are required.");
   }
   if(!ModelState.IsValid)return View(model);
   u.FullName=model.FullName;
   u.Email=model.Email;
   u.Role=model.Role;
   u.IsActive=model.IsActive;
   await db.SaveChangesAsync();
   TempData["Success"]="User updated.";
   return RedirectToAction(nameof(Users));
 }
 [Authorize(Roles="Admin"),HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeleteUser(int id){
   var u=await db.Users.FindAsync(id);
   if(u!=null && !string.Equals(u.Role,"Admin",StringComparison.OrdinalIgnoreCase) && !u.Username.Equals(User.Identity?.Name,StringComparison.OrdinalIgnoreCase))
   {
     // Discussion replies do not cascade from users (SQL Server allows only one cascade path), so remove them first:
     // answers to this user's comments, then the comments themselves.
     var replyIds=await db.ForumReplies.Where(x=>x.UserId==u.Id).Select(x=>x.Id).ToListAsync();
     if(replyIds.Count>0)
     {
       var answers=await db.ForumReplies.Where(x=>x.ParentReplyId!=null&&replyIds.Contains(x.ParentReplyId.Value)).ToListAsync();
       db.ForumReplies.RemoveRange(answers);
       await db.SaveChangesAsync();
       var ownReplies=await db.ForumReplies.Where(x=>x.UserId==u.Id).ToListAsync();
       db.ForumReplies.RemoveRange(ownReplies);
       await db.SaveChangesAsync();
     }
     ImageUpload.DeleteLocal(u.ProfilePictureUrl,WebRoot(),"avatars");
     db.Users.Remove(u);
     await db.SaveChangesAsync();
   }
   return RedirectToAction(nameof(Users));
 }
 [HttpGet] public async Task<IActionResult> EditResource(int id){var r=await db.Resources.FindAsync(id);return r==null?NotFound():View(r);}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> EditResource(Resource model){if(!ModelState.IsValid)return View(model);var r=await db.Resources.FindAsync(model.Id);if(r==null)return NotFound();r.Title=model.Title;r.Category=model.Category;r.Description=model.Description;r.Content=model.Content;r.ResourceType=model.ResourceType;r.MediaUrl=model.MediaUrl;r.PdfUrl=model.PdfUrl;r.ImageUrl=model.ImageUrl;r.AudioUrl=model.AudioUrl;r.DurationMinutes=model.DurationMinutes;r.Price=model.Price;r.IsPublished=model.IsPublished;await db.SaveChangesAsync();TempData["Success"]="Resource updated.";return RedirectToAction(nameof(Index));}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeleteResource(int id){var r=await db.Resources.FindAsync(id);if(r!=null){db.Resources.Remove(r);await db.SaveChangesAsync();}return RedirectToAction(nameof(Index));}
}

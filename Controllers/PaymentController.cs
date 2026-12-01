using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using TheLearningParadise.Data;
using TheLearningParadise.Models;
using TheLearningParadise.Services;

namespace TheLearningParadise.Controllers;

[Authorize(Roles="Student")]
public class PaymentController : Controller
{
    private readonly AppDbContext db;
    private readonly IWebHostEnvironment environment;
    public PaymentController(AppDbContext db, IWebHostEnvironment environment) { this.db = db; this.environment = environment; }
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Checkout(int id)
    {
        var course = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (course == null) return NotFound();
        if (course.Price <= 0) return RedirectToAction("Details", "Resources", new { id });
        if (await db.CoursePayments.AnyAsync(x => x.UserId == UserId && x.ResourceId == id && x.Status == "Verified"))
            return RedirectToAction("Learn", "Student", new { id });
        return View(course);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrder(int id, string? paymentReference, string? proofUrl)
    {
        var course = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (course == null) return NotFound();
        if (course.Price <= 0) return RedirectToAction("Details", "Resources", new { id });

        var existing = await db.CoursePayments.FirstOrDefaultAsync(x =>
            x.UserId == UserId && x.ResourceId == id && (x.Status == "Pending" || x.Status == "Verified"));
        if (existing != null) return RedirectToAction(nameof(Qr), new { id = existing.Id });

        var order = new CoursePayment {
            UserId=UserId, ResourceId=course.Id, Amount=course.Price,
            OrderId=$"TLP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000,9999)}",
            Status="Pending", PaymentReference=paymentReference, ProofUrl=proofUrl
        };
        db.CoursePayments.Add(order);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Qr), new { id=order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Qr(int id)
    {
        var order=await db.CoursePayments.Include(x=>x.Resource).FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==UserId);
        if(order==null)return NotFound();
        // The bank QR and account details the administrator saved under Admin > Payment settings.
        ViewBag.Settings=await db.PaymentSettings.OrderBy(x=>x.Id).FirstOrDefaultAsync();
        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> QrImage(int id)
    {
        var order=await db.CoursePayments.FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==UserId);
        if(order==null)return NotFound();
        var payload=$"TheLearningParadise|Order:{order.OrderId}|Course:{order.ResourceId}|Amount:NPR {order.Amount:0.00}";
        using var generator=new QRCodeGenerator();
        using var data=generator.CreateQrCode(payload,QRCodeGenerator.ECCLevel.Q);
        return File(new PngByteQRCode(data).GetGraphic(12),"image/png");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitPayment(int id, string? paymentReference, string? proofUrl, IFormFile? screenshot)
    {
        var order=await db.CoursePayments.FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==UserId);
        if(order==null)return NotFound();
        order.PaymentReference=paymentReference;
        if (screenshot != null && screenshot.Length > 0)
        {
            var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath) ? Path.Combine(environment.ContentRootPath, "wwwroot") : environment.WebRootPath;
            var saved = await ImageUpload.SaveAsync(screenshot, webRoot, "payment-proofs", "payment-" + order.Id, 5 * 1024 * 1024);
            if (saved.Url == null)
            {
                TempData["Error"] = saved.Error ?? "Upload a JPG, PNG or WebP screenshot under 5 MB.";
                return RedirectToAction(nameof(Qr), new { id });
            }
            order.ProofUrl = saved.Url;
        }
        else if (!string.IsNullOrWhiteSpace(proofUrl))
        {
            // Only web links are accepted (a javascript: link would run when an admin clicks it).
            if (proofUrl.Trim().Length > 500 || !Uri.TryCreate(proofUrl.Trim(), UriKind.Absolute, out var proofUri) ||
                (proofUri.Scheme != Uri.UriSchemeHttp && proofUri.Scheme != Uri.UriSchemeHttps))
            {
                TempData["Error"] = "The screenshot link must be a valid http or https address.";
                return RedirectToAction(nameof(Qr), new { id });
            }
            order.ProofUrl = proofUri.AbsoluteUri;
        }
        order.Status="Pending";
        await db.SaveChangesAsync();
        var courseTitle = (await db.Resources.FindAsync(order.ResourceId))?.Title ?? "your course";
        db.Notifications.Add(new Notification { UserId = UserId, Title = "Payment submitted", Message = $"Your payment for {courseTitle} has been submitted and is waiting for verification.", Type = "Payment", LinkUrl = Url.Action("History", "Payment") });
        await db.SaveChangesAsync();
        TempData["Success"]="Payment submitted for admin verification. Access will unlock after approval.";
        return RedirectToAction(nameof(History));
    }

    public async Task<IActionResult> History() =>
        View(await db.CoursePayments.Include(x=>x.Resource).Where(x=>x.UserId==UserId).OrderByDescending(x=>x.CreatedAt).ToListAsync());
}

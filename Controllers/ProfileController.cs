using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;
using TheLearningParadise.Services;
namespace TheLearningParadise.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private const long MaxPictureBytes = 2 * 1024 * 1024;
    private readonly AppDbContext db;
    private readonly IWebHostEnvironment env;
    private readonly IPasswordService passwords;

    public ProfileController(AppDbContext db, IWebHostEnvironment env, IPasswordService passwords)
    {
        this.db = db;
        this.env = env;
        this.passwords = passwords;
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string WebRoot() => string.IsNullOrWhiteSpace(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;
    private IActionResult BackTo(string? fragment = null) =>
        LocalRedirect((Url.Action(nameof(Index), "Profile") ?? "/Profile") + (fragment == null ? "" : "#" + fragment));

    public async Task<IActionResult> Index()
    {
        var uid = UserId();
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == uid);
        if (user == null)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        var progress = await db.Progress.Where(x => x.UserId == uid).ToListAsync();
        var purchasedIds = await db.CoursePayments
            .Where(x => x.UserId == uid && x.Status == "Verified" && x.Resource != null && x.Resource.Price > 0)
            .Select(x => x.ResourceId).Distinct().ToListAsync();
        var quizzes = await db.AssessmentAttempts.Include(x => x.Resource)
            .Where(x => x.UserId == uid).OrderByDescending(x => x.AttemptedAt).ToListAsync();
        var labs = await db.LabAttempts.Include(x => x.VirtualLab)
            .Where(x => x.UserId == uid).OrderByDescending(x => x.StartedAt).ToListAsync();

        var completedIds = progress.Where(p => p.Completed).Select(p => p.ResourceId).Distinct().ToList();
        var finished = await db.Resources.Where(r => completedIds.Contains(r.Id)).OrderBy(r => r.Title).ToListAsync();

        var myPostIds = await db.ForumPosts.Where(x => x.UserId == uid).Select(x => x.Id).ToListAsync();
        var myReplyIds = await db.ForumReplies.Where(x => x.UserId == uid).Select(x => x.Id).ToListAsync();
        var likes = await db.ForumReactions.CountAsync(x => x.Value > 0 &&
            ((x.TargetType == "Post" && myPostIds.Contains(x.TargetId)) || (x.TargetType == "Reply" && myReplyIds.Contains(x.TargetId))));

        var model = new ProfileViewModel
        {
            User = user,
            PurchasedCourses = purchasedIds.Count,
            CompletedCourses = completedIds.Count,
            InProgressCourses = progress.Where(p => !p.Completed && p.ProgressPercent > 0).Select(p => p.ResourceId).Distinct().Count(),
            LabsCompleted = labs.Where(l => l.Completed).Select(l => l.VirtualLabId).Distinct().Count(),
            QuizAttempts = quizzes.Count,
            AverageQuizPercent = quizzes.Count == 0 ? 0 : (int)Math.Round(quizzes.Average(a => a.Total == 0 ? 0 : a.Score * 100.0 / a.Total)),
            Discussions = myPostIds.Count,
            Replies = myReplyIds.Count,
            LikesReceived = likes,
            Certificates = finished.Select(r => new CourseCardViewModel { Course = r, Percent = 100, Completed = true, Purchased = purchasedIds.Contains(r.Id) }).ToList(),
            RecentQuizzes = quizzes.Take(5).ToList(),
            RecentLabs = labs.Take(5).ToList(),
            MyPosts = await db.ForumPosts.Where(x => x.UserId == uid).OrderByDescending(x => x.CreatedAt).Take(5).ToListAsync()
        };
        return View(model);
    }

    [AllowAnonymous]
    public async Task<IActionResult> View(int id)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (user == null) return NotFound();

        var completedIds = await db.Progress.AsNoTracking()
            .Where(x => x.UserId == id && x.Completed)
            .Select(x => x.ResourceId)
            .Distinct()
            .ToListAsync();

        var completedCourses = await db.Resources.AsNoTracking()
            .Where(x => completedIds.Contains(x.Id))
            .OrderBy(x => x.Title)
            .ToListAsync();

        var postIds = await db.ForumPosts.AsNoTracking()
            .Where(x => x.UserId == id)
            .Select(x => x.Id)
            .ToListAsync();

        var replyIds = await db.ForumReplies.AsNoTracking()
            .Where(x => x.UserId == id)
            .Select(x => x.Id)
            .ToListAsync();

        var likes = await db.ForumReactions.AsNoTracking().CountAsync(x => x.Value > 0 &&
            ((x.TargetType == "Post" && postIds.Contains(x.TargetId)) ||
             (x.TargetType == "Reply" && replyIds.Contains(x.TargetId))));

        var model = new PublicProfileViewModel
        {
            User = user,
            CompletedCourses = completedCourses.Count,
            Discussions = postIds.Count,
            Replies = replyIds.Count,
            LikesReceived = likes,
            CompletedCourseList = completedCourses,
            RecentPosts = await db.ForumPosts.AsNoTracking()
                .Where(x => x.UserId == id)
                .OrderByDescending(x => x.CreatedAt)
                .Take(6)
                .ToListAsync()
        };

        ViewData["Title"] = user.FullName + "'s Profile";
        return View("View", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string? fullName, string? bio)
    {
        fullName = (fullName ?? string.Empty).Trim();
        bio = (bio ?? string.Empty).Trim();
        if (fullName.Length < 2 || fullName.Length > 50)
        {
            TempData["Error"] = "Your name must be between 2 and 50 characters.";
            return BackTo("edit");
        }
        if (bio.Length > 300)
        {
            TempData["Error"] = "Your bio can be at most 300 characters.";
            return BackTo("edit");
        }

        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == UserId());
        if (user == null) return NotFound();
        user.FullName = fullName;
        user.Bio = bio.Length == 0 ? null : bio;
        await db.SaveChangesAsync();
        await RefreshSignInAsync(user);   // so the new name shows everywhere straight away

        TempData["Success"] = "Profile updated.";
        return BackTo();
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<IActionResult> UploadPicture(IFormFile? picture)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == UserId());
        if (user == null) return NotFound();

        var saved = await ImageUpload.SaveAsync(picture, WebRoot(), "avatars", "user-" + user.Id, MaxPictureBytes);
        if (saved.Url == null)
        {
            TempData["Error"] = saved.Error ?? "The picture could not be saved.";
            return BackTo("edit");
        }

        ImageUpload.DeleteLocal(user.ProfilePictureUrl, WebRoot(), "avatars");
        user.ProfilePictureUrl = saved.Url;
        await db.SaveChangesAsync();
        TempData["Success"] = "Profile picture updated.";
        return BackTo();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePicture()
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == UserId());
        if (user == null) return NotFound();
        ImageUpload.DeleteLocal(user.ProfilePictureUrl, WebRoot(), "avatars");
        user.ProfilePictureUrl = null;
        await db.SaveChangesAsync();
        TempData["Success"] = "Profile picture removed.";
        return BackTo();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string? currentPassword, string? newPassword, string? confirmPassword)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == UserId());
        if (user == null) return NotFound();

        if (string.IsNullOrEmpty(currentPassword) || !passwords.Verify(currentPassword, user.PasswordHash))
        {
            TempData["Error"] = "Your current password is not correct.";
            return BackTo("security");
        }
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 8)
        {
            TempData["Error"] = "The new password must contain at least 8 characters.";
            return BackTo("security");
        }
        if (newPassword != confirmPassword)
        {
            TempData["Error"] = "The new passwords do not match.";
            return BackTo("security");
        }

        user.PasswordHash = passwords.Hash(newPassword);
        await db.SaveChangesAsync();
        TempData["Success"] = "Password changed.";
        return BackTo("security");
    }

    private async Task RefreshSignInAsync(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("Username", user.Username)
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }
}

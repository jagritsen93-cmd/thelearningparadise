using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;

namespace TheLearningParadise.Controllers;

[Authorize]
public class StudentController : Controller
{
    private readonly AppDbContext db;
    private readonly IWebHostEnvironment env;
    public StudentController(AppDbContext db, IWebHostEnvironment env)
    {
        this.db = db;
        this.env = env;
    }

    public async Task<IActionResult> Index()
    {
        var uid = UserId();
        var isStaff = User.IsInRole("Admin") || User.IsInRole("Instructor");
        var allResources = await db.Resources.Where(x => x.IsPublished).OrderByDescending(x => x.CreatedAt).ToListAsync();
        var progress = await db.Progress.Where(x => x.UserId == uid).ToListAsync();
        var verified = await db.CoursePayments.Where(x => x.UserId == uid && x.Status == "Verified").ToListAsync();
        // When each paid course was bought (latest verified payment wins).
        var boughtAt = verified.GroupBy(x => x.ResourceId).ToDictionary(g => g.Key, g => g.Max(x => x.VerifiedAt ?? x.CreatedAt));

        CourseCardViewModel Card(Resource r, bool purchased)
        {
            var rows = progress.Where(p => p.ResourceId == r.Id).ToList();
            return new CourseCardViewModel
            {
                Course = r,
                Percent = rows.Count == 0 ? 0 : rows.Max(p => p.ProgressPercent),
                Completed = rows.Any(p => p.Completed),
                Purchased = purchased,
                PurchasedAt = purchased && boughtAt.ContainsKey(r.Id) ? boughtAt[r.Id] : (DateTime?)null,
                LastActivity = rows.Count == 0 ? (DateTime?)null : rows.Max(p => p.LastActivityAt)
            };
        }

        // Courses the student paid for are kept completely separate from free ones.
        var purchasedCards = allResources
            .Where(r => r.Price > 0 && boughtAt.ContainsKey(r.Id))
            .Select(r => Card(r, true))
            .OrderByDescending(c => c.LastActivity ?? c.PurchasedAt ?? c.Course.CreatedAt)
            .ToList();

        List<CourseCardViewModel> freeCards;
        if (isStaff)
        {
            // Admins and instructors can open every course, so show them all.
            freeCards = allResources.Select(r => Card(r, false)).ToList();
        }
        else
        {
            // Free courses the student has actually started.
            freeCards = allResources
                .Where(r => r.Price <= 0 && progress.Any(p => p.ResourceId == r.Id))
                .Select(r => Card(r, false))
                .OrderByDescending(c => c.LastActivity ?? c.Course.CreatedAt)
                .ToList();
        }

        var tracked = purchasedCards.Concat(freeCards).ToList();
        var model = new StudentDashboardViewModel
        {
            Purchased = purchasedCards,
            FreeCourses = freeCards,
            IsStaff = isStaff,
            OverallPercent = tracked.Count == 0 ? 0 : (int)Math.Round(tracked.Average(c => c.Percent)),
            CompletedCount = tracked.Count(c => c.Completed),
            PendingPayments = await db.CoursePayments.CountAsync(x => x.UserId == uid && x.Status == "Pending"),
            LabsCompleted = await db.LabAttempts.Where(x => x.UserId == uid && x.Completed).Select(x => x.VirtualLabId).Distinct().CountAsync(),
            LabsAttempted = await db.LabAttempts.Where(x => x.UserId == uid).Select(x => x.VirtualLabId).Distinct().CountAsync(),
            Notifications = await db.Notifications.Where(x => x.UserId == uid).OrderByDescending(x => x.CreatedAt).Take(5).ToListAsync()
        };
        ViewBag.UnreadNotifications = await db.Notifications.CountAsync(x => x.UserId == uid && !x.IsRead);
        return View(model);
    }

    public async Task<IActionResult> Notifications()
    {
        var items = await db.Notifications.Where(x => x.UserId == UserId()).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync();
        foreach (var item in items.Where(x => !x.IsRead)) item.IsRead = true;
        await db.SaveChangesAsync();
        return View(items);
    }

    public async Task<IActionResult> Learn(int id, int module = 1)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (resource == null) return NotFound();
        if (!await HasCourseAccess(resource))
        {
            TempData["Error"] = "This is a paid course. Complete the payment verification first.";
            return RedirectToAction("Checkout", "Payment", new { id });
        }

        module = Math.Clamp(module, 1, 5);
        var progress = await GetOrCreateProgress(resource.Id);
        if (module > 1 && !IsModuleComplete(progress, module - 1))
        {
            TempData["Error"] = $"Complete Module {module - 1} before moving to Module {module}.";
            return RedirectToAction(nameof(Learn), new { id, module = module - 1 });
        }
        var modules = BuildModules(resource.Content, progress);
        var current = modules.FirstOrDefault(x => x.Number == module) ?? modules[0];

        ViewBag.Module = current.Number;
        ViewBag.Modules = modules;
        ViewBag.Completed = progress.Completed;
        ViewBag.ProgressPercent = progress.ProgressPercent;
        ViewBag.ContentCompleted = progress.ContentCompleted;
        ViewBag.VideoCompleted = progress.VideoCompleted;
        ViewBag.PdfCompleted = progress.PdfCompleted;
        ViewBag.HasVideo = !string.IsNullOrWhiteSpace(resource.MediaUrl);
        ViewBag.HasPdf = !string.IsNullOrWhiteSpace(resource.PdfUrl);
        return View(resource);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkActivity(int id, string activity, int module = 0)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (resource == null) return NotFound();
        if (!await HasCourseAccess(resource)) return Forbid();

        var progress = await GetOrCreateProgress(id);
        switch (activity?.ToLowerInvariant())
        {
            case "module":
                if (module < 1 || module > 5) return BadRequest();
                if (module > 1 && !IsModuleComplete(progress, module - 1))
                    return BadRequest("Complete the previous module first.");
                SetModuleComplete(progress, module);
                break;
            case "content": progress.ContentCompleted = true; break;
            case "video": progress.VideoCompleted = true; break;
            case "pdf": progress.PdfCompleted = true; break;
            default: return BadRequest();
        }

        progress.LastActivityAt = DateTime.UtcNow;
        progress.ProgressPercent = CalculatePercent(resource, progress);
        if (progress.ProgressPercent >= 100)
        {
            progress.Completed = true;
            progress.CompletedAt ??= DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        var nextModule = activity?.Equals("module", StringComparison.OrdinalIgnoreCase) == true && module < 5
            ? module + 1
            : 0;
        return Json(new { ok = true, percent = progress.ProgressPercent, completed = progress.Completed, module, nextModule });
    }

    // "Complete Module" is a normal form post followed by a normal redirect, so it keeps working even if the
    // page's JavaScript fails, and any problem is shown to the student instead of failing silently.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteModule(int id, int module)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (resource == null) return NotFound();
        if (!await HasCourseAccess(resource))
        {
            TempData["Error"] = "This is a paid course. Complete the payment verification first.";
            return RedirectToAction("Checkout", "Payment", new { id });
        }

        module = Math.Clamp(module, 1, 5);
        try
        {
            var progress = await GetOrCreateProgress(resource.Id);
            if (module > 1 && !IsModuleComplete(progress, module - 1))
            {
                TempData["Error"] = $"Complete Module {module - 1} before Module {module}.";
                return RedirectToAction(nameof(Learn), new { id, module = module - 1 });
            }

            SetModuleComplete(progress, module);
            progress.LastActivityAt = DateTime.UtcNow;
            progress.ProgressPercent = CalculatePercent(resource, progress);
            if (progress.ProgressPercent >= 100)
            {
                progress.Completed = true;
                progress.CompletedAt ??= DateTime.UtcNow;
            }
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Could not save your progress: " + ex.GetBaseException().Message;
            return RedirectToAction(nameof(Learn), new { id, module });
        }

        if (module < 5)
        {
            TempData["Success"] = $"Module {module} completed. Welcome to Module {module + 1}.";
            return RedirectToAction(nameof(Learn), new { id, module = module + 1 });
        }
        TempData["Success"] = "Module 5 completed. Finish the remaining activities to earn your certificate.";
        return RedirectToAction(nameof(Learn), new { id, module = 5 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProgress(int id, int percent)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (resource == null) return NotFound();
        if (!await HasCourseAccess(resource)) return Forbid();
        var progress = await GetOrCreateProgress(id);
        progress.ProgressPercent = Math.Max(progress.ProgressPercent, Math.Clamp(percent, 0, 99));
        progress.LastActivityAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Json(new { ok = true, percent = progress.ProgressPercent, completed = progress.Completed });
    }

    public async Task<IActionResult> DownloadCertificate(int id)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (resource == null) return NotFound();
        var progress = await db.Progress.FirstOrDefaultAsync(x => x.UserId == UserId() && x.ResourceId == id && x.Completed);
        if (progress == null)
        {
            TempData["Error"] = "Complete all five modules and the required media activities before downloading the certificate.";
            return RedirectToAction(nameof(Learn), new { id, module = 1 });
        }
        var user = await db.Users.FindAsync(UserId());
        var certificateNo = $"TLP-{id:0000}-{UserId():0000}-{progress.CompletedAt:yyyyMMdd}";
        var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;
        var templatePath = Path.Combine(webRoot, "certificates", "certificate-template.jpg");
        if (!System.IO.File.Exists(templatePath))
        {
            TempData["Error"] = "The certificate template is missing on the server (wwwroot/certificates/certificate-template.jpg).";
            return RedirectToAction(nameof(Learn), new { id, module = 1 });
        }
        var displayName = user?.FullName ?? "Student";
        var bytes = BuildCertificatePdf(templatePath, displayName, resource.Title, progress.CompletedAt ?? DateTime.UtcNow, certificateNo);
        var fileSafeName = Regex.Replace(CleanPdfText(displayName, "Student"), @"[^A-Za-z0-9]+", "-").Trim('-');
        if (fileSafeName.Length == 0) fileSafeName = "Student";
        return File(bytes, "application/pdf", $"TheLearningParadise-Certificate-{fileSafeName}.pdf");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        TempData["Error"] = "Finish the five modules and required learning activities. The course completes automatically at 100%.";
        return RedirectToAction(nameof(Learn), new { id, module = 1 });
    }

    private async Task<Progress> GetOrCreateProgress(int resourceId)
    {
        var progress = await db.Progress.Where(x => x.UserId == UserId() && x.ResourceId == resourceId).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (progress != null) return progress;
        progress = new Progress { UserId = UserId(), ResourceId = resourceId, ProgressPercent = 0, LastActivityAt = DateTime.UtcNow };
        db.Progress.Add(progress);
        await db.SaveChangesAsync();
        return progress;
    }

    private static List<CourseModuleViewModel> BuildModules(string content, Progress p)
    {
        // Always expose exactly five sequential modules. The previous implementation
        // split on arbitrary headings, which could make a long course appear to jump
        // from Module 1 to Module 5. We now distribute the course paragraphs evenly.
        var paragraphs = content
            .Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToList();

        var titles = new[]
        {
            "Foundations & Goals",
            "Core Concepts",
            "Worked Examples",
            "Guided Practice",
            "Application & Review"
        };

        var modules = new List<CourseModuleViewModel>();
        var chunk = Math.Max(1, (int)Math.Ceiling(paragraphs.Count / 5d));
        for (var i = 0; i < 5; i++)
        {
            var selected = paragraphs.Skip(i * chunk).Take(chunk).ToList();
            if (selected.Count == 0)
            {
                selected.Add("Review the key ideas from this course and connect them to a small practical task.\n\nWrite down what you would build, test, or explain after this module.");
            }

            // Remove markdown heading markers from the display while keeping the text.
            var cleaned = selected.Select(x => Regex.Replace(x, @"^#{1,3}\s*", "")).ToList();
            modules.Add(new CourseModuleViewModel
            {
                Number = i + 1,
                Title = $"Module {i + 1} — {titles[i]}",
                Content = string.Join("\n\n", cleaned),
                Completed = IsModuleComplete(p, i + 1)
            });
        }
        return modules;
    }

    private static bool IsModuleComplete(Progress p, int module) => module switch
    {
        1 => p.Module1Completed,
        2 => p.Module2Completed,
        3 => p.Module3Completed,
        4 => p.Module4Completed,
        5 => p.Module5Completed,
        _ => false
    };

    private static void SetModuleComplete(Progress p, int module)
    {
        // Learners must complete modules in sequence. The server rejects skipping ahead.
        if (module > 1 && !IsModuleComplete(p, module - 1)) return;
        switch (module)
        {
            case 1: p.Module1Completed = true; break;
            case 2: p.Module2Completed = true; break;
            case 3: p.Module3Completed = true; break;
            case 4: p.Module4Completed = true; break;
            case 5: p.Module5Completed = true; break;
        }
    }

    private static int CalculatePercent(Resource resource, Progress p)
    {
        var total = 5 + (!string.IsNullOrWhiteSpace(resource.MediaUrl) ? 1 : 0) + (!string.IsNullOrWhiteSpace(resource.PdfUrl) ? 1 : 0);
        var done = (p.Module1Completed ? 1 : 0) + (p.Module2Completed ? 1 : 0) + (p.Module3Completed ? 1 : 0) + (p.Module4Completed ? 1 : 0) + (p.Module5Completed ? 1 : 0);
        if (!string.IsNullOrWhiteSpace(resource.MediaUrl) && p.VideoCompleted) done++;
        if (!string.IsNullOrWhiteSpace(resource.PdfUrl) && p.PdfCompleted) done++;
        return (int)Math.Round(done / (double)total * 100);
    }

    private async Task<bool> HasCourseAccess(Resource resource)
    {
        if (resource.Price <= 0 || User.IsInRole("Admin") || User.IsInRole("Instructor")) return true;
        return await db.CoursePayments.AnyAsync(x => x.UserId == UserId() && x.ResourceId == resource.Id && x.Status == "Verified");
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---- Certificate PDF -------------------------------------------------------------------
    // Standard Helvetica / Helvetica-Bold glyph widths (per 1000 em) for ASCII 32..126.
    // Used to measure text so long names and course titles are fitted to the template instead of guessed.
    private static readonly int[] HelveticaWidths = { 278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556, 1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556, 333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556, 556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584 };
    private static readonly int[] HelveticaBoldWidths = { 278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611, 975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556, 333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611, 611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584 };

    // Layout, in PDF points (origin bottom-left, page 842.25 x 595.5), measured from the certificate template.
    private const double PageWidth = 842.25, PageHeight = 595.5;
    private const double TextLeft = 59.6;          // left edge of the template's text column
    private const double TextMaxWidth = 335;       // column ends before the black banner (starts at x~418)
    private const double NameBaseline = 325;       // sits just above the template's blue underline (y~310)

    /// <summary>Makes text safe for the PDF's Helvetica font: removes accents, maps curly quotes, drops anything else non-ASCII.</summary>
    private static string CleanPdfText(string? value, string fallback = "")
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        var sb = new StringBuilder();
        foreach (var ch in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            var c = ch switch
            {
                '\u2018' or '\u2019' => '\'',
                '\u201C' or '\u201D' => '"',
                '\u2013' or '\u2014' => '-',
                _ => ch
            };
            if (c >= 32 && c <= 126) sb.Append(c);
            else if (char.IsWhiteSpace(c)) sb.Append(' ');
        }
        var cleaned = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        return cleaned.Length == 0 ? fallback : cleaned;
    }

    private static double TextWidth(string text, bool bold, double size)
    {
        var table = bold ? HelveticaBoldWidths : HelveticaWidths;
        double total = 0;
        foreach (var c in text) total += c >= 32 && c <= 126 ? table[c - 32] : 556;
        return total * size / 1000d;
    }

    private static double FitSize(string text, bool bold, double max, double min, double width)
    {
        for (var size = max; size >= min; size -= 0.5)
            if (TextWidth(text, bold, size) <= width) return size;
        return min;
    }

    private static List<string> WrapText(string text, bool bold, double size, double width)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && TextWidth(candidate, bold, size) > width)
            {
                lines.Add(line);
                line = word;
            }
            else line = candidate;
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }

    private static (int Width, int Height) ReadJpegSize(byte[] b)
    {
        var i = 2; // skip the SOI marker
        while (i + 9 < b.Length)
        {
            if (b[i] != 0xFF) { i++; continue; }
            var marker = b[i + 1];
            if (marker == 0xD8 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7)) { i += 2; continue; }
            var length = (b[i + 2] << 8) | b[i + 3];
            if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                return ((b[i + 7] << 8) | b[i + 8], (b[i + 5] << 8) | b[i + 6]);
            i += 2 + length;
        }
        throw new InvalidDataException("Could not read the certificate template image size.");
    }

    private static string Num(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static byte[] BuildCertificatePdf(string templatePath, string name, string course, DateTime date, string number)
    {
        // The template (A4 landscape) is embedded as a full-page image. It has a blank name area and a blank
        // body area, so the text below is simply drawn on top of it: nothing has to be "covered up".
        var imageBytes = System.IO.File.ReadAllBytes(templatePath);
        var (imageWidth, imageHeight) = ReadJpegSize(imageBytes);

        var content = new StringBuilder();
        static string Esc(string value) => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        void Text(string font, double size, string color, double x, double y, string value) =>
            content.Append($"BT /{font} {Num(size)} Tf {color} rg {Num(x)} {Num(y)} Td ({Esc(value)}) Tj ET\n");

        content.Append($"q {Num(PageWidth)} 0 0 {Num(PageHeight)} 0 0 cm /Im1 Do Q\n");

        // Student name: two centered lines.
        // First word on line 1, remaining name on line 2.
        var safeName = CleanPdfText(name, "Student");

        var nameParts = safeName.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries
        );

        string nameLine1;
        string nameLine2;

        if (nameParts.Length >= 2)
        {
            nameLine1 = nameParts[0];
            nameLine2 = string.Join(" ", nameParts.Skip(1));
        }
        else
        {
            nameLine1 = safeName;
            nameLine2 = "";
        }

        // Keep both lines large and readable.
        var nameSize = FitSize(
            nameLine2.Length > 0 ? nameLine2 : nameLine1,
            true,
            40,
            32,
            TextMaxWidth
        );

        // Center of the certificate's text area.
        var nameCenterX = TextLeft + (TextMaxWidth / 2) -50;

        // Center each line individually.
        var line1Width = TextWidth(nameLine1, true, nameSize);
        var line1X = nameCenterX - (line1Width / 2);

        var line2Width = nameLine2.Length > 0
            ? TextWidth(nameLine2, true, nameSize)
            : 0;

        var line2X = nameCenterX - (line2Width / 2);

        // First name
        Text(
            "F2",
            nameSize,
            "0.05 0.40 0.85",
            line1X,
            NameBaseline + nameSize * 1.80,
            nameLine1
        );

        // Surname / remaining name
        if (!string.IsNullOrWhiteSpace(nameLine2))
        {
            Text(
                "F2",
                nameSize,
                "0.05 0.40 0.85",
                line2X,
                NameBaseline + nameSize * 0.40,

                nameLine2
            );
        }

        // Body text under the underline.
        Text("F1", 13, "0.07 0.10 0.15", TextLeft, 286, "has successfully completed the course");

        var safeCourse = CleanPdfText(course, "the course");
        double courseSize = 20;
        List<string> courseLines;
        while (true)
        {
            courseLines = WrapText(safeCourse, true, courseSize, TextMaxWidth);
            if ((courseLines.Count <= 2 && courseLines.All(l => TextWidth(l, true, courseSize) <= TextMaxWidth)) || courseSize <= 12) break;
            courseSize -= 1;
        }
        if (courseLines.Count > 2) courseLines = courseLines.Take(2).ToList();
        var cursorY = 258d;
        foreach (var line in courseLines)
        {
            Text("F2", courseSize, "0.05 0.40 0.85", TextLeft, cursorY, line);
            cursorY -= courseSize * 1.25;
        }
        cursorY -= 6;
        Text("F1", 11, "0.25 0.31 0.38", TextLeft, cursorY, "We wish you continued success in your learning journey.");
        cursorY -= 22;
        var dateText = date.ToString("dd MMMM yyyy", CultureInfo.InvariantCulture);
        Text("F1", 9, "0.42 0.46 0.52", TextLeft, cursorY, $"Completed on {dateText}  |  Certificate No. {CleanPdfText(number)}");

        var contentBytes = Encoding.Latin1.GetBytes(content.ToString());
        var objects = new List<byte[]>();
        var offsets = new List<long>();
        void Add(string value) => objects.Add(Encoding.Latin1.GetBytes(value));

        Add("<< /Type /Catalog /Pages 2 0 R >>");
        Add("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Num(PageWidth)} {Num(PageHeight)}] /Resources << /XObject << /Im1 4 0 R >> /Font << /F1 5 0 R /F2 6 0 R >> >> /Contents 7 0 R >>");
        Add($"<< /Type /XObject /Subtype /Image /Width {imageWidth} /Height {imageHeight} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {imageBytes.Length} >>\nstream\n" + Encoding.Latin1.GetString(imageBytes) + "\nendstream");
        Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        Add($"<< /Length {contentBytes.Length} >>\nstream\n{content}endstream");

        using var output = new MemoryStream();
        output.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            output.Write(Encoding.ASCII.GetBytes($"{i + 1} 0 obj\n"));
            output.Write(objects[i]);
            output.Write(Encoding.ASCII.GetBytes("\nendobj\n"));
        }
        var xref = output.Position;
        output.Write(Encoding.ASCII.GetBytes($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets) output.Write(Encoding.ASCII.GetBytes($"{offset:0000000000} 00000 n \n"));
        output.Write(Encoding.ASCII.GetBytes($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF"));
        return output.ToArray();
    }
}

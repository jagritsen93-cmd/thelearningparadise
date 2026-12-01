using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;
using TheLearningParadise.Services;
namespace TheLearningParadise.Controllers;

public class ForumController : Controller
{
    private readonly AppDbContext db;
    private readonly ILinkPreviewService previews;

    public ForumController(AppDbContext db, ILinkPreviewService previews)
    {
        this.db = db;
        this.previews = previews;
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private bool IsStaff() => User.IsInRole("Admin") || User.IsInRole("Instructor");
    private IActionResult Back(int postId) => LocalRedirect((Url.Action(nameof(Index), "Forum") ?? "/Forum") + "#post-" + postId);

    private static string? Truncate(string? value, int max) =>
        value == null ? null : (value.Length <= max ? value : value.Substring(0, max));

    // ------------------------------------------------------------------ reading

    public async Task<IActionResult> Index()
    {
        var uid = UserId();
        var posts = await db.ForumPosts.Include(x => x.User).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync();
        var postIds = posts.Select(x => x.Id).ToList();
        var replies = await db.ForumReplies.Include(x => x.User)
            .Where(x => postIds.Contains(x.PostId)).OrderBy(x => x.CreatedAt).ToListAsync();
        var replyIds = replies.Select(x => x.Id).ToList();
        var reactions = await db.ForumReactions
            .Where(x => (x.TargetType == "Post" && postIds.Contains(x.TargetId)) || (x.TargetType == "Reply" && replyIds.Contains(x.TargetId)))
            .ToListAsync();

        var model = posts.Select(p => BuildPost(p, replies, reactions, uid)).ToList();
        return View(model);
    }

    private static ForumPostViewModel BuildPost(ForumPost p, List<ForumReply> allReplies, List<ForumReaction> reactions, int uid)
    {
        var vm = new ForumPostViewModel
        {
            Post = p,
            Body = p.Body,
            ResourceUrl = p.ResourceUrl,
            ResourceType = p.ResourceType,
            ResourceTitle = p.ResourceTitle,
            ResourceThumbnail = p.ResourceThumbnailUrl,
            ResourceSource = p.ResourceSource
        };

        // Older posts kept the link as a line of text at the end of the message; show those as cards too.
        if (string.IsNullOrWhiteSpace(vm.ResourceUrl))
        {
            var legacy = LinkHelpers.SplitLegacyResource(p.Body);
            if (legacy.Url != null)
            {
                vm.Body = legacy.Body;
                vm.ResourceUrl = legacy.Url;
                vm.ResourceType = legacy.Type;
                vm.ResourceTitle = p.Title;
            }
        }

        if (!string.IsNullOrWhiteSpace(vm.ResourceUrl) && Uri.TryCreate(vm.ResourceUrl, UriKind.Absolute, out var parsed))
        {
            vm.YouTubeId = LinkHelpers.YouTubeId(parsed);
            if (vm.YouTubeId != null && string.IsNullOrWhiteSpace(vm.ResourceThumbnail))
                vm.ResourceThumbnail = LinkHelpers.YouTubeThumbnail(vm.YouTubeId);
            if (string.IsNullOrWhiteSpace(vm.ResourceSource))
                vm.ResourceSource = vm.YouTubeId != null ? "YouTube" : (parsed.Host.StartsWith("www.") ? parsed.Host.Substring(4) : parsed.Host);
        }

        var postReactions = reactions.Where(r => r.TargetType == "Post" && r.TargetId == p.Id).ToList();
        vm.Likes = postReactions.Count(r => r.Value > 0);
        vm.Dislikes = postReactions.Count(r => r.Value < 0);
        vm.MyReaction = postReactions.Where(r => r.UserId == uid).Select(r => r.Value).FirstOrDefault();

        var postReplies = allReplies.Where(r => r.PostId == p.Id).ToList();
        vm.ReplyCount = postReplies.Count;

        ForumReplyViewModel Make(ForumReply r)
        {
            var rr = reactions.Where(x => x.TargetType == "Reply" && x.TargetId == r.Id).ToList();
            return new ForumReplyViewModel
            {
                Reply = r,
                Likes = rr.Count(x => x.Value > 0),
                Dislikes = rr.Count(x => x.Value < 0),
                MyReaction = rr.Where(x => x.UserId == uid).Select(x => x.Value).FirstOrDefault()
            };
        }

        foreach (var top in postReplies.Where(r => r.ParentReplyId == null))
        {
            var node = Make(top);
            node.Children = postReplies.Where(r => r.ParentReplyId == top.Id).Select(Make).ToList();
            vm.Replies.Add(node);
        }
        return vm;
    }

    // ------------------------------------------------------------------ new discussion

    [Authorize]
    public IActionResult Create() => View(new ForumPost());

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? title, string? body, string? resourceUrl, string? resourceType, string? resourceTitle, CancellationToken ct)
    {
        title = (title ?? string.Empty).Trim();
        body = (body ?? string.Empty).Trim();
        var model = new ForumPost { Title = title, Body = body };
        ViewBag.ResourceUrl = resourceUrl;
        ViewBag.ResourceType = resourceType;
        ViewBag.ResourceTitle = resourceTitle;

        if (title.Length < 3 || title.Length > 120)
        {
            ModelState.AddModelError("", "The title must be between 3 and 120 characters.");
            return View(model);
        }
        if (body.Length < 10 || body.Length > 1800)
        {
            ModelState.AddModelError("", "The message must be between 10 and 1,800 characters.");
            return View(model);
        }

        Uri? link = null;
        if (!string.IsNullOrWhiteSpace(resourceUrl))
        {
            var candidate = resourceUrl.Trim();
            if (candidate.Length > 500 || !Uri.TryCreate(candidate, UriKind.Absolute, out link) ||
                (link.Scheme != Uri.UriSchemeHttp && link.Scheme != Uri.UriSchemeHttps))
            {
                ModelState.AddModelError("", "Please enter a valid http or https resource link.");
                return View(model);
            }
        }

        var post = new ForumPost { UserId = UserId(), Title = title, Body = body, CreatedAt = DateTime.UtcNow };
        if (link != null)
        {
            // Look the link up on the server: thumbnail, real title and source. If the site cannot be reached the
            // post still works and simply shows a plain card.
            var preview = await previews.BuildAsync(link, resourceType, title, ct);
            post.ResourceUrl = Truncate(preview.Url, 500);
            post.ResourceType = Truncate(preview.Kind, 40);
            post.ResourceTitle = string.IsNullOrWhiteSpace(resourceTitle) ? Truncate(preview.Title, 200) : Truncate(resourceTitle.Trim(), 200);
            post.ResourceThumbnailUrl = Truncate(preview.ThumbnailUrl, 500);
            post.ResourceSource = Truncate(preview.Source, 200);
        }

        db.ForumPosts.Add(post);
        await db.SaveChangesAsync();
        TempData["Success"] = "Discussion posted successfully.";
        return Back(post.Id);
    }

    // ------------------------------------------------------------------ replies

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int postId, int? parentReplyId, string? body)
    {
        body = (body ?? string.Empty).Trim();
        var post = await db.ForumPosts.FirstOrDefaultAsync(x => x.Id == postId);
        if (post == null) return NotFound();
        if (body.Length < 1 || body.Length > 1500)
        {
            TempData["Error"] = "A reply must be between 1 and 1,500 characters.";
            return Back(postId);
        }

        ForumReply? parent = null;
        int? parentId = null;
        if (parentReplyId.HasValue)
        {
            parent = await db.ForumReplies.FirstOrDefaultAsync(x => x.Id == parentReplyId.Value && x.PostId == postId);
            if (parent == null)
            {
                TempData["Error"] = "The comment you replied to no longer exists.";
                return Back(postId);
            }
            // Threads are one level deep: answering an answer attaches to the top-level comment.
            parentId = parent.ParentReplyId ?? parent.Id;
        }

        var uid = UserId();
        db.ForumReplies.Add(new ForumReply { PostId = postId, UserId = uid, ParentReplyId = parentId, Body = body, CreatedAt = DateTime.UtcNow });

        var me = await db.Users.FindAsync(uid);
        var who = me?.FullName ?? "Someone";
        var excerpt = body.Length <= 120 ? body : body.Substring(0, 120) + "...";
        var link = (Url.Action(nameof(Index), "Forum") ?? "/Forum") + "#post-" + postId;

        void Notify(int targetUserId, string title)
        {
            if (targetUserId == uid) return;
            db.Notifications.Add(new Notification { UserId = targetUserId, Title = title, Message = who + ": " + excerpt, Type = "Info", LinkUrl = link });
        }
        Notify(post.UserId, "New reply to your discussion");
        if (parent != null && parent.UserId != post.UserId) Notify(parent.UserId, "Someone replied to your comment");

        await db.SaveChangesAsync();
        TempData["Success"] = "Reply posted.";
        return Back(postId);
    }

    // ------------------------------------------------------------------ likes / dislikes

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> React(string type, int id, int value)
    {
        if ((type != "Post" && type != "Reply") || (value != 1 && value != -1)) return BadRequest();

        int postId;
        if (type == "Post")
        {
            if (!await db.ForumPosts.AnyAsync(x => x.Id == id)) return NotFound();
            postId = id;
        }
        else
        {
            var found = await db.ForumReplies.Where(x => x.Id == id).Select(x => new { x.PostId }).FirstOrDefaultAsync();
            if (found == null) return NotFound();
            postId = found.PostId;
        }

        var uid = UserId();
        try
        {
            var existing = await db.ForumReactions.FirstOrDefaultAsync(x => x.UserId == uid && x.TargetType == type && x.TargetId == id);
            if (existing == null) db.ForumReactions.Add(new ForumReaction { UserId = uid, TargetType = type, TargetId = id, Value = value });
            else if (existing.Value == value) db.ForumReactions.Remove(existing);   // clicking the same button again undoes it
            else existing.Value = value;                                            // switching like <-> dislike
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // A double click raced with itself; report the current state below.
        }

        var all = await db.ForumReactions.Where(x => x.TargetType == type && x.TargetId == id).Select(x => new { x.UserId, x.Value }).ToListAsync();
        var likes = all.Count(x => x.Value > 0);
        var dislikes = all.Count(x => x.Value < 0);
        var mine = all.Where(x => x.UserId == uid).Select(x => x.Value).FirstOrDefault();

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Json(new { likes, dislikes, mine });
        return Back(postId);
    }

    // ------------------------------------------------------------------ deleting

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePost(int id)
    {
        var post = await db.ForumPosts.FirstOrDefaultAsync(x => x.Id == id);
        if (post == null) return RedirectToAction(nameof(Index));
        if (post.UserId != UserId() && !IsStaff()) return Forbid();

        var replies = await db.ForumReplies.Where(x => x.PostId == id).ToListAsync();
        var replyIds = replies.Select(x => x.Id).ToList();
        var reactions = await db.ForumReactions
            .Where(x => (x.TargetType == "Post" && x.TargetId == id) || (x.TargetType == "Reply" && replyIds.Contains(x.TargetId)))
            .ToListAsync();
        db.ForumReactions.RemoveRange(reactions);

        // Answers to comments first, then the comments, then the post (parent links have no cascade).
        db.ForumReplies.RemoveRange(replies.Where(x => x.ParentReplyId != null));
        await db.SaveChangesAsync();
        db.ForumReplies.RemoveRange(replies.Where(x => x.ParentReplyId == null));
        db.ForumPosts.Remove(post);
        await db.SaveChangesAsync();

        TempData["Success"] = "Discussion deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReply(int id)
    {
        var reply = await db.ForumReplies.FirstOrDefaultAsync(x => x.Id == id);
        if (reply == null) return RedirectToAction(nameof(Index));
        if (reply.UserId != UserId() && !IsStaff()) return Forbid();

        var children = await db.ForumReplies.Where(x => x.ParentReplyId == id).ToListAsync();
        var ids = children.Select(x => x.Id).ToList();
        ids.Add(id);
        var reactions = await db.ForumReactions.Where(x => x.TargetType == "Reply" && ids.Contains(x.TargetId)).ToListAsync();
        db.ForumReactions.RemoveRange(reactions);
        db.ForumReplies.RemoveRange(children);
        await db.SaveChangesAsync();
        db.ForumReplies.Remove(reply);
        await db.SaveChangesAsync();

        TempData["Success"] = "Reply deleted.";
        return Back(reply.PostId);
    }
}

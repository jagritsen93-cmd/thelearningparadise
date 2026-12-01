namespace TheLearningParadise.Models;

public class AvatarViewModel
{
    public string Name { get; set; } = "";
    public string? Url { get; set; }
    public string Size { get; set; } = "md";   // xs, sm, md, lg, xl
}

public class CourseCardViewModel
{
    public Resource Course { get; set; } = new();
    public int Percent { get; set; }
    public bool Completed { get; set; }
    public bool Purchased { get; set; }
    public DateTime? PurchasedAt { get; set; }
    public DateTime? LastActivity { get; set; }
}

public class StudentDashboardViewModel
{
    public List<CourseCardViewModel> Purchased { get; set; } = new();
    public List<CourseCardViewModel> FreeCourses { get; set; } = new();
    public int OverallPercent { get; set; }
    public int CompletedCount { get; set; }
    public int PendingPayments { get; set; }
    public int LabsCompleted { get; set; }
    public int LabsAttempted { get; set; }
    public bool IsStaff { get; set; }
    public List<Notification> Notifications { get; set; } = new();
}

public class ForumReplyViewModel
{
    public ForumReply Reply { get; set; } = new();
    public int Likes { get; set; }
    public int Dislikes { get; set; }
    public int MyReaction { get; set; }
    public List<ForumReplyViewModel> Children { get; set; } = new();
}

public class ForumPostViewModel
{
    public ForumPost Post { get; set; } = new();
    public string Body { get; set; } = "";
    public string? ResourceUrl { get; set; }
    public string? ResourceType { get; set; }
    public string? ResourceTitle { get; set; }
    public string? ResourceThumbnail { get; set; }
    public string? ResourceSource { get; set; }
    public string? YouTubeId { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }
    public int MyReaction { get; set; }
    public int ReplyCount { get; set; }
    public List<ForumReplyViewModel> Replies { get; set; } = new();
}

public class ProfileViewModel
{
    public User User { get; set; } = new();
    public int PurchasedCourses { get; set; }
    public int CompletedCourses { get; set; }
    public int InProgressCourses { get; set; }
    public int LabsCompleted { get; set; }
    public int QuizAttempts { get; set; }
    public int AverageQuizPercent { get; set; }
    public int Discussions { get; set; }
    public int Replies { get; set; }
    public int LikesReceived { get; set; }
    public List<CourseCardViewModel> Certificates { get; set; } = new();
    public List<AssessmentAttempt> RecentQuizzes { get; set; } = new();
    public List<LabAttempt> RecentLabs { get; set; } = new();
    public List<ForumPost> MyPosts { get; set; } = new();
}

public class PublicProfileViewModel
{
    public User User { get; set; } = new();
    public int CompletedCourses { get; set; }
    public int Discussions { get; set; }
    public int Replies { get; set; }
    public int LikesReceived { get; set; }
    public List<Resource> CompletedCourseList { get; set; } = new();
    public List<ForumPost> RecentPosts { get; set; } = new();
}

public class ReactionBarViewModel
{
    public string Type { get; set; } = "Post";   // "Post" or "Reply"
    public int Id { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }
    public int Mine { get; set; }                // 1 = I liked, -1 = I disliked, 0 = nothing
    public bool CanReact { get; set; }
}

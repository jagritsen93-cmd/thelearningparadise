using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Models;
namespace TheLearningParadise.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<User> Users => Set<User>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Progress> Progress => Set<Progress>();
    public DbSet<ForumPost> ForumPosts => Set<ForumPost>();
    public DbSet<AssessmentQuestion> AssessmentQuestions => Set<AssessmentQuestion>();
    public DbSet<AssessmentAttempt> AssessmentAttempts => Set<AssessmentAttempt>();
    public DbSet<CoursePayment> CoursePayments => Set<CoursePayment>();
    public DbSet<VirtualLab> VirtualLabs => Set<VirtualLab>();
    public DbSet<LabAttempt> LabAttempts => Set<LabAttempt>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ForumReply> ForumReplies => Set<ForumReply>();
    public DbSet<ForumReaction> ForumReactions => Set<ForumReaction>();
    public DbSet<PaymentSettings> PaymentSettings => Set<PaymentSettings>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();
        b.Entity<User>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Progress>().HasIndex(x => new { x.UserId, x.ResourceId }).IsUnique();
        b.Entity<Progress>().HasOne(x => x.User).WithMany(x => x.Progress).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Progress>().HasOne(x => x.Resource).WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Notification>().HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
        b.Entity<Notification>().HasOne(x => x.User).WithMany(x => x.Notifications).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ForumPost>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AssessmentQuestion>().HasOne(x => x.Resource).WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AssessmentAttempt>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AssessmentAttempt>().HasOne(x => x.Resource).WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Cascade);
        // SQL Server needs explicit precision/scale for monetary decimal values.
        b.Entity<CoursePayment>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Resource>().Property(x => x.Price).HasPrecision(18, 2);

        b.Entity<CoursePayment>().HasIndex(x => x.OrderId).IsUnique();
        b.Entity<CoursePayment>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CoursePayment>().HasOne(x => x.Resource).WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<VirtualLab>().HasIndex(x => x.Title);
        b.Entity<LabAttempt>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        // Discussion replies. The user link is NoAction because Users -> ForumPosts -> ForumReplies already cascades
        // (SQL Server rejects two cascade paths); AdminController.DeleteUser removes a user's replies first.
        b.Entity<ForumReply>().HasOne(x => x.Post).WithMany(x => x.Replies).HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ForumReply>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<ForumReply>().HasOne(x => x.ParentReply).WithMany().HasForeignKey(x => x.ParentReplyId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<ForumReply>().HasIndex(x => new { x.PostId, x.CreatedAt });
        b.Entity<ForumReaction>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ForumReaction>().HasIndex(x => new { x.UserId, x.TargetType, x.TargetId }).IsUnique();
        b.Entity<LabAttempt>().HasOne(x => x.VirtualLab).WithMany().HasForeignKey(x => x.VirtualLabId).OnDelete(DeleteBehavior.Cascade);
    }
}

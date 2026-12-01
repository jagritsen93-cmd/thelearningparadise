using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class User
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string FullName { get; set; } = "";
    [Required, StringLength(40)] public string Username { get; set; } = "";
    [Required, EmailAddress, StringLength(120)] public string Email { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    [Required] public string Role { get; set; } = "Student";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    [StringLength(300)] public string? ProfilePictureUrl { get; set; }
    [StringLength(300)] public string? Bio { get; set; }
    public ICollection<Progress> Progress { get; set; } = new List<Progress>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}

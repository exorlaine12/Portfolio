namespace portfolio.Models;

// What the public viewer pages are allowed to know about a user.
//
// It deliberately has NO e-mail address and NO password hash, so those
// can never end up on a page that anybody (even without an account) can open.
public class PublicProfile
{
    public long UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Bio { get; set; }

    public string? ProfileImageUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    // How many courses / projects the user has added
    public int CourseCount { get; set; }

    public int ProjectCount { get; set; }
}

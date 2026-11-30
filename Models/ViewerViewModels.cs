namespace portfolio.Models;

// Models used by the public (read-only) viewer pages.

// Numbers shown on the viewer home page
public class SiteStats
{
    public int Members { get; set; }
    public int Courses { get; set; }
    public int Projects { get; set; }
}

// Viewer home page: a few of the newest members, courses and projects
public class ViewerHomeViewModel
{
    public SiteStats Stats { get; set; } = new();
    public List<PublicProfile> Profiles { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
}

// One member's public profile with everything they have added
public class ProfileDetailsViewModel
{
    public PublicProfile Profile { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
}

// One course with the projects that belong to it
public class CourseDetailsViewModel
{
    public Course Course { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
}

// ---- small models for the shared partial views ----

// "Added by ..." (a course or project can have no owner yet)
public record OwnerRef(long? UserId, string? Name, string? Username);

// The course list used on several viewer pages
public record CourseTableModel(List<Course> Courses, bool ShowOwner = true);

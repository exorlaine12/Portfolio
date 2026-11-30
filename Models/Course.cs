using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace portfolio.Models;

public class Course
{
    public long CourseId { get; set; }

    [Required]
    [StringLength(20)]
    [RegularExpression(@"^[A-Z0-9]+$", ErrorMessage = "Use uppercase letters and numbers only")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public string? Semester { get; set; }
    public string? AcademicYear { get; set; }
    public string? Description { get; set; }

    // Display only. These come from the database and are never read from a
    // posted form ([BindNever]), so nobody can claim a course for another user.

    // The user who added the course
    [BindNever] public long? UserId { get; set; }
    [BindNever] public string? OwnerName { get; set; }
    [BindNever] public string? OwnerUsername { get; set; }

    // How many projects use this course
    [BindNever] public int ProjectCount { get; set; }
}

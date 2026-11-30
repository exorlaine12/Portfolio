using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace portfolio.Models;

public class Project
{
    public long ProjectId { get; set; }

    [Required]
    public long CourseId { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    public DateTime? CompletedDate { get; set; }

    [StringLength(500)]
    [RegularExpression(@"^(https?:\/\/)?((www|m)\.)?(youtube\.com\/(watch\?v=|shorts\/)|youtu\.be\/)[A-Za-z0-9_-]{11}",
        ErrorMessage = "Enter a valid YouTube link")]
    [Display(Name = "YouTube Video URL")]
    public string? VideoUrl { get; set; }

    // Display only
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public List<Image> Images { get; set; } = new();
    public List<ProjectLink> Links { get; set; } = new();
    public List<ProjectDocument> Documents { get; set; } = new();

    // The user who added the project. Display only and never read from a
    // posted form ([BindNever]), so nobody can claim a project for another user.
    [BindNever] public long? UserId { get; set; }
    [BindNever] public string? OwnerName { get; set; }
    [BindNever] public string? OwnerUsername { get; set; }

    // Form input
    [Display(Name = "Or paste image URLs (one per line)")]
    public string? ImageUrls { get; set; }

    [Display(Name = "Links (one per line)")]
    public string? LinksText { get; set; }

    // Ids of existing images the user ticked "Remove" on (Edit page)
    public List<long>? RemoveImageIds { get; set; }

    // Existing documents selected for removal on the Edit page
    public List<long>? RemoveDocumentIds { get; set; }
}

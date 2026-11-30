using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectDocument
{
    public long DocumentId { get; set; }
    public long ProjectId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string PublicUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
}

using portfolio.Models;

namespace portfolio.Services;

// Stores PDF, DOC and DOCX files in wwwroot/uploads/documents.
public class DocumentStorage
{
    public const long MaxBytes = 20 * 1024 * 1024; // 20 MB each
    public const int MaxFiles = 10;
    private const string UrlPrefix = "/uploads/documents/";
    private static readonly string[] AllowedExtensions = { ".pdf", ".doc", ".docx" };
    private readonly string _directory;

    public DocumentStorage(IWebHostEnvironment env)
    {
        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        _directory = Path.Combine(webRoot, "uploads", "documents");
        Directory.CreateDirectory(_directory);
    }

    public async Task<List<ProjectDocument>> SaveAsync(IEnumerable<IFormFile>? files)
    {
        var list = (files ?? Enumerable.Empty<IFormFile>()).Where(f => f.Length > 0).ToList();
        if (list.Count > MaxFiles)
            throw new ArgumentException($"You can upload up to {MaxFiles} documents at a time.");

        var saved = new List<ProjectDocument>();
        try
        {
            foreach (var file in list)
            {
                if (file.Length > MaxBytes)
                    throw new ArgumentException($"'{Path.GetFileName(file.FileName)}' exceeds the 20 MB limit.");

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                    throw new ArgumentException("Only PDF, DOC and DOCX files are allowed.");

                var header = new byte[8];
                await using (var input = file.OpenReadStream())
                    await input.ReadAtLeastAsync(header, 4, throwOnEndOfStream: false);

                bool valid = ext switch
                {
                    ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
                    ".doc" => header[0] == 0xD0 && header[1] == 0xCF && header[2] == 0x11 && header[3] == 0xE0,
                    ".docx" => header[0] == 0x50 && header[1] == 0x4B,
                    _ => false
                };
                if (!valid)
                    throw new ArgumentException($"'{Path.GetFileName(file.FileName)}' does not appear to be a valid {ext.ToUpperInvariant()} file.");

                var storedName = Guid.NewGuid().ToString("N") + ext;
                var path = Path.Combine(_directory, storedName);
                await using (var output = File.Create(path))
                    await file.CopyToAsync(output);

                saved.Add(new ProjectDocument
                {
                    FileName = Path.GetFileName(file.FileName),
                    PublicUrl = UrlPrefix + storedName,
                    FileType = ext.TrimStart('.').ToUpperInvariant(),
                    FileSize = file.Length
                });
            }
            return saved;
        }
        catch
        {
            Delete(saved.Select(x => x.PublicUrl));
            throw;
        }
    }

    public void Delete(IEnumerable<string> urls)
    {
        foreach (var url in urls) Delete(url);
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !url.StartsWith(UrlPrefix, StringComparison.Ordinal)) return;
        try
        {
            var path = Path.Combine(_directory, Path.GetFileName(url));
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

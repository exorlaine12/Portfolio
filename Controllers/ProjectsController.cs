using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;

namespace Portfolio.Controllers;

// "My projects": add, edit and delete the projects of the signed-in user.
// Visitors who are not logged in are sent to the login page.
// (Everybody can see all projects on the public viewer pages.)
[Authorize]
public class ProjectsController : Controller
{
    // Up to 10 photos (10 MB each) and 10 documents (20 MB each)
    private const long MaxRequestBytes = 320L * 1024 * 1024;

    private readonly ProjectRepository _projects;
    private readonly CourseRepository _courses;
    private readonly ImageStorage _images;
    private readonly DocumentStorage _documents;
    private readonly ILogger<ProjectsController> _log;
    private readonly IWebHostEnvironment _env;

    public ProjectsController(
        ProjectRepository projects,
        CourseRepository courses,
        ImageStorage images,
        DocumentStorage documents,
        ILogger<ProjectsController> log,
        IWebHostEnvironment env)
    {
        _log = log;
        _env = env;
        _projects = projects;
        _courses = courses;
        _images = images;
        _documents = documents;
    }

    // The id of the signed-in user
    private long UserId => User.GetUserId() ?? throw new UnauthorizedAccessException();

    // Only the projects of the signed-in user
    public async Task<IActionResult> Index() => View(await _projects.GetAllAsync(userId: UserId));

    public async Task<IActionResult> Create()
    {
        await LoadCourses();
        return View(new Project());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Create(Project project, List<IFormFile>? imageFiles, List<IFormFile>? documentFiles)
    {
        if (!ModelState.IsValid) { await LoadCourses(project.CourseId); return View(project); }

        var uploaded = new List<string>();
        var uploadedDocuments = new List<ProjectDocument>();
        try
        {
            project.VideoUrl = NormalizeVideoUrl(project.VideoUrl);
            var links = ParseLinks(project.LinksText);

            uploaded = await _images.SaveAsync(imageFiles);
            uploadedDocuments = await _documents.SaveAsync(documentFiles);

            var imageUrls = SplitLines(project.ImageUrls);
            imageUrls.InsertRange(0, uploaded);

            var newProjectId = await _projects.AddAsync(project, UserId, imageUrls, links);
            await _projects.SaveDocumentsAsync(newProjectId, UserId, uploadedDocuments);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _images.Delete(uploaded);
            _documents.Delete(uploadedDocuments.Select(d => d.PublicUrl));
            ModelState.AddModelError("", FriendlyMessage(ex));
            await LoadCourses(project.CourseId);
            return View(project);
        }
    }

    public async Task<IActionResult> Edit(long id)
    {
        var project = await _projects.GetByIdAsync(id);

        // Somebody else's project looks the same as a project that doesn't exist
        if (project is null || project.UserId != UserId) return NotFound();

        project.LinksText = string.Join(Environment.NewLine, project.Links.Select(l => l.Url));
        await LoadCourses(project.CourseId);
        return View(project);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Edit(long id, Project project, List<IFormFile>? imageFiles, List<IFormFile>? documentFiles)
    {
        if (id != project.ProjectId) return BadRequest();

        // Check the owner before anything is saved or uploaded
        var existing = await _projects.GetByIdAsync(id);
        if (existing is null || existing.UserId != UserId) return NotFound();

        if (!ModelState.IsValid) { await ReloadForEdit(project); return View(project); }

        var uploaded = new List<string>();
        var uploadedDocuments = new List<ProjectDocument>();
        try
        {
            project.VideoUrl = NormalizeVideoUrl(project.VideoUrl);
            var links = ParseLinks(project.LinksText);

            uploaded = await _images.SaveAsync(imageFiles);
            uploadedDocuments = await _documents.SaveAsync(documentFiles);

            var imageUrls = SplitLines(project.ImageUrls);
            imageUrls.InsertRange(0, uploaded);

            var removed = await _projects.UpdateAsync(
                project, UserId, imageUrls, project.RemoveImageIds ?? new List<long>(), links);

            // Database is updated, now it is safe to delete the old files
            _images.Delete(removed);
            var removedDocuments = await _projects.SaveDocumentsAsync(
                id, UserId, uploadedDocuments, project.RemoveDocumentIds);
            _documents.Delete(removedDocuments);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _images.Delete(uploaded);
            _documents.Delete(uploadedDocuments.Select(d => d.PublicUrl));
            ModelState.AddModelError("", FriendlyMessage(ex));
            await ReloadForEdit(project);
            return View(project);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project is null || project.UserId != UserId) return NotFound();

        // false = it was removed (or taken over) in the meantime
        if (await _projects.DeleteAsync(id, UserId))
        {
            _images.Delete(project.Images.Select(i => i.PublicUrl));
            _documents.Delete(project.Documents.Select(d => d.PublicUrl));
        }

        return RedirectToAction(nameof(Index));
    }

    // The course list only offers the signed-in user's own courses
    private async Task LoadCourses(long? selected = null)
    {
        ViewBag.Courses = new SelectList(await _courses.GetAllAsync(userId: UserId), "CourseId", "Code", selected);
    }

    // Re-show the Edit form after an error: the existing photos are not posted back.
    private async Task ReloadForEdit(Project project)
    {
        var current = await _projects.GetByIdAsync(project.ProjectId);
        project.Images = current?.Images ?? new();
        project.Documents = current?.Documents ?? new();
        await LoadCourses(project.CourseId);
    }

    private string FriendlyMessage(Exception ex)
    {
        if (ex is ArgumentException || ex is InvalidOperationException)
            return ex.Message;

        _log.LogError(ex, "Saving project failed");

        var msg = "Something went wrong while saving the project. Please try again.";
        // While developing, show the real reason on the page
        if (_env.IsDevelopment())
            msg += " (" + ex.GetType().Name + ": " + ex.Message + ")";
        return msg;
    }

    // "youtube.com/watch?v=..." -> "https://youtube.com/watch?v=..."
    private static string? NormalizeVideoUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!LinkHelper.TryNormalize(raw, out var url))
            throw new ArgumentException("The YouTube link is not a valid web address.");
        return url;
    }

    private static List<string> ParseLinks(string? text)
    {
        var result = new List<string>();
        foreach (var line in SplitLines(text))
        {
            if (!LinkHelper.TryNormalize(line, out var url))
                throw new ArgumentException($"\"{line}\" is not a valid link. Use a full address such as https://www.facebook.com/yourpage");

            if (!result.Contains(url, StringComparer.OrdinalIgnoreCase))
                result.Add(url);
        }
        return result;
    }

    private static List<string> SplitLines(string? text) =>
        (text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;

namespace Portfolio.Controllers;

[Authorize]
public class ProjectsController : Controller
{
    // 10 photos x 10 MB + form fields
    private const long MaxRequestBytes = 110L * 1024 * 1024;

    private readonly ProjectRepository _projects;
    private readonly CourseRepository _courses;
    private readonly ImageStorage _images;
    private readonly ILogger<ProjectsController> _log;
    private readonly IWebHostEnvironment _env;

    public ProjectsController(
        ProjectRepository projects,
        CourseRepository courses,
        ImageStorage images,
        ILogger<ProjectsController> log,
        IWebHostEnvironment env)
    {
        _log = log;
        _env = env;
        _projects = projects;
        _courses = courses;
        _images = images;
    }

    public async Task<IActionResult> Index() => View(await _projects.GetAllAsync());

    public async Task<IActionResult> Create()
    {
        await LoadCourses();
        return View(new Project());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Create(Project project, List<IFormFile>? imageFiles)
    {
        if (!ModelState.IsValid) { await LoadCourses(project.CourseId); return View(project); }

        var uploaded = new List<string>();
        try
        {
            project.VideoUrl = NormalizeVideoUrl(project.VideoUrl);
            var links = ParseLinks(project.LinksText);

            uploaded = await _images.SaveAsync(imageFiles);

            var imageUrls = SplitLines(project.ImageUrls);
            imageUrls.InsertRange(0, uploaded);

            await _projects.AddAsync(project, imageUrls, links);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _images.Delete(uploaded);
            ModelState.AddModelError("", FriendlyMessage(ex));
            await LoadCourses(project.CourseId);
            return View(project);
        }
    }

    public async Task<IActionResult> Edit(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project is null) return NotFound();
        project.LinksText = string.Join(Environment.NewLine, project.Links.Select(l => l.Url));
        await LoadCourses(project.CourseId);
        return View(project);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Edit(long id, Project project, List<IFormFile>? imageFiles)
    {
        if (id != project.ProjectId) return BadRequest();
        if (!ModelState.IsValid) { await ReloadForEdit(project); return View(project); }

        var uploaded = new List<string>();
        try
        {
            project.VideoUrl = NormalizeVideoUrl(project.VideoUrl);
            var links = ParseLinks(project.LinksText);

            uploaded = await _images.SaveAsync(imageFiles);

            var imageUrls = SplitLines(project.ImageUrls);
            imageUrls.InsertRange(0, uploaded);

            var removed = await _projects.UpdateAsync(
                project, imageUrls, project.RemoveImageIds ?? new List<long>(), links);

            // Database is updated, now it is safe to delete the old files
            _images.Delete(removed);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _images.Delete(uploaded);
            ModelState.AddModelError("", FriendlyMessage(ex));
            await ReloadForEdit(project);
            return View(project);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        await _projects.DeleteAsync(id);

        if (project is not null)
            _images.Delete(project.Images.Select(i => i.PublicUrl));

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCourses(long? selected = null)
    {
        ViewBag.Courses = new SelectList(await _courses.GetAllAsync(), "CourseId", "Code", selected);
    }

    // Re-show the Edit form after an error: the existing photos are not posted back.
    private async Task ReloadForEdit(Project project)
    {
        project.Images = (await _projects.GetByIdAsync(project.ProjectId))?.Images ?? new();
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

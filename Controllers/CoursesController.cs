using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;

namespace Portfolio.Controllers;

// "My courses": add, edit and delete the courses of the signed-in user.
// Visitors who are not logged in are sent to the login page.
// (Everybody can see all courses on the public viewer pages.)
[Authorize]
public class CoursesController : Controller
{
    private readonly CourseRepository _courses;
    public CoursesController(CourseRepository courses) => _courses = courses;

    // The id of the signed-in user
    private long UserId => User.GetUserId() ?? throw new UnauthorizedAccessException();

    // Only the courses of the signed-in user
    public async Task<IActionResult> Index() => View(await _courses.GetAllAsync(userId: UserId));

    public IActionResult Create() => View(new Course());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course)
    {
        if (!ModelState.IsValid) return View(course);
        try { await _courses.AddAsync(course, UserId); return RedirectToAction(nameof(Index)); }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(nameof(Course.Code), "You already have a course with this code.");
            return View(course);
        }
        catch (Exception ex) { ModelState.AddModelError("", ex.Message); return View(course); }
    }

    public async Task<IActionResult> Edit(long id)
    {
        var course = await _courses.GetByIdAsync(id);

        // Somebody else's course looks the same as a course that doesn't exist
        return course is null || course.UserId != UserId ? NotFound() : View(course);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, Course course)
    {
        if (id != course.CourseId) return BadRequest();
        if (!ModelState.IsValid) return View(course);
        try
        {
            // false = the course doesn't exist or belongs to somebody else
            if (!await _courses.UpdateAsync(course, UserId)) return NotFound();
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(nameof(Course.Code), "You already have a course with this code.");
            return View(course);
        }
        catch (Exception ex) { ModelState.AddModelError("", ex.Message); return View(course); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            if (!await _courses.DeleteAsync(id, UserId)) return NotFound();
        }
        catch (PostgresException ex) when (ex.SqlState == "23503")
        {
            TempData["Error"] = "Cannot delete this course because it still has projects. Delete or move those projects first.";
        }
        catch (Exception ex) { TempData["Error"] = "Cannot delete this course. " + ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}

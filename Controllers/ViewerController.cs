using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using portfolio.Models;

namespace Portfolio.Controllers;

// THE PUBLIC VIEWER PAGES (the first pages of the site)
//
// Anyone can open them, with or without an account, and they are
// read-only: this controller has only GET actions, so it can't
// create, edit or delete anything. Changing a profile, a course or a
// project is done on the pages that need a login (Auth, Courses, Projects).
[AllowAnonymous]
public class ViewerController : Controller
{
    private readonly ViewerRepository _viewer;
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    public ViewerController(
        ViewerRepository viewer,
        CourseRepository courses,
        ProjectRepository projects)
    {
        _viewer = viewer;
        _courses = courses;
        _projects = projects;
    }

    // =====================================
    // HOME (the first page)
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(new ViewerHomeViewModel
        {
            Stats = await _viewer.GetStatsAsync(),
            Profiles = await _viewer.GetLatestProfilesAsync(4),
            Courses = await _courses.GetLatestAsync(6),
            Projects = await _projects.GetLatestAsync(3)
        });
    }

    // =====================================
    // PROFILES: every user
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Profiles()
    {
        return View(await _viewer.GetProfilesAsync());
    }

    // One user with the courses and projects they added
    [HttpGet]
    public async Task<IActionResult> ProfileDetails(long id)
    {
        var profile = await _viewer.GetProfileAsync(id);

        if (profile is null)
            return Missing("profile");

        return View(new ProfileDetailsViewModel
        {
            Profile = profile,
            Courses = await _courses.GetAllAsync(userId: id),
            Projects = await _projects.GetAllAsync(
                userId: id,
                newestFirst: true)
        });
    }

    // =====================================
    // COURSES: every course and who added it
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Courses()
    {
        return View(await _courses.GetAllAsync());
    }

    // One course with the projects that belong to it
    [HttpGet]
    public async Task<IActionResult> CourseDetails(long id)
    {
        var course = await _courses.GetByIdAsync(id);

        if (course is null)
            return Missing("course");

        return View(new CourseDetailsViewModel
        {
            Course = course,
            Projects = await _projects.GetAllAsync(
                courseId: id,
                newestFirst: true)
        });
    }

    // =====================================
    // PROJECTS: every project of every user
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Projects()
    {
        return View(await _projects.GetAllAsync(newestFirst: true));
    }

    [HttpGet]
    public async Task<IActionResult> ProjectDetails(long id)
    {
        var project = await _projects.GetByIdAsync(id);

        if (project is null)
            return Missing("project");

        return View(project);
    }

    // A friendly "not found" page instead of an empty 404
    private IActionResult Missing(string what)
    {
        Response.StatusCode = StatusCodes.Status404NotFound;

        return View("NotFound", what);
    }
}

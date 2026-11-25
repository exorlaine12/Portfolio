
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using Portfolio.Models;
using System.Diagnostics;

namespace Portfolio.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ProjectRepository _projects;
    private readonly CourseRepository _courses;

    public HomeController(
        ProjectRepository projects,
        CourseRepository courses)
    {
        _projects = projects;
        _courses = courses;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.CourseCount =
            (await _courses.GetAllAsync()).Count;

        return View(await _projects.GetAllAsync());
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(
            new ErrorViewModel
            {
                RequestId =
                    Activity.Current?.Id ??
                    HttpContext.TraceIdentifier
            });
    }
}

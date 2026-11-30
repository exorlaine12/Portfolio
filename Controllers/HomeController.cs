
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Models;
using System.Diagnostics;

namespace Portfolio.Controllers;

// Open to everyone: the error page must also work for visitors
// who have no account.
[AllowAnonymous]
public class HomeController : Controller
{
    // The first page of the site is now the public viewer page.
    // This keeps old /Home links working.
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Viewer");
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

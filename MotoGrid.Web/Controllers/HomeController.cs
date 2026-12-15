using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MotoGrid.Web.Models;

namespace MotoGrid.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>Page for unhandled server errors (500).</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        this.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    /// <summary>
    /// Pages for HTTP status codes such as 404 (Not Found) and 403 (Forbidden).
    /// Called by UseStatusCodePagesWithReExecute.
    /// </summary>
    [Route("/Home/StatusCode/{code:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCodePage(int code)
    {
        if (code == StatusCodes.Status404NotFound)
        {
            return View("NotFound");
        }

        return View("StatusCode", code);
    }
}

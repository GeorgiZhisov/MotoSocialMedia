using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MotoGrid.Services.Users;
using MotoGrid.Services.Users.Models;
using MotoGrid.Web.Infrastructure;

namespace MotoGrid.Web.Controllers;

public class ProfileController : Controller
{
    private readonly IUserService users;

    public ProfileController(IUserService users)
    {
        this.users = users;
    }

    /// <summary>
    /// Public profile page. Without an id it shows the profile of the logged-in user.
    /// </summary>
    public async Task<IActionResult> Index(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            if (this.User.Identity?.IsAuthenticated != true)
            {
                return this.Challenge();
            }

            id = this.User.GetUserId();
        }

        var profile = await this.users.GetProfileAsync(id);
        if (profile is null)
        {
            return this.NotFound();
        }

        return this.View(profile);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var model = await this.users.GetForEditAsync(this.User.GetUserId());
        if (model is null)
        {
            return this.NotFound();
        }

        return this.View(model);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Edit(ProfileFormModel input)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(input);
        }

        var updated = await this.users.UpdateProfileAsync(this.User.GetUserId(), input);
        if (!updated)
        {
            return this.NotFound();
        }

        this.TempData["Success"] = "Профилът е обновен.";
        return this.RedirectToAction(nameof(this.Index));
    }
}

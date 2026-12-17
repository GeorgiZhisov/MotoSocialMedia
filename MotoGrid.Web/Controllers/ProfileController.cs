using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MotoGrid.Data.Models;
using MotoGrid.Services.Follows;
using MotoGrid.Services.Posts;
using MotoGrid.Services.Users;
using MotoGrid.Services.Users.Models;
using MotoGrid.Web.Infrastructure;

namespace MotoGrid.Web.Controllers;

public class ProfileController : Controller
{
    private readonly IUserService users;
    private readonly IFollowService follows;
    private readonly IPostService posts;
    private readonly SignInManager<ApplicationUser> signInManager;

    public ProfileController(IUserService users, IFollowService follows, IPostService posts, SignInManager<ApplicationUser> signInManager)
    {
        this.users = users;
        this.follows = follows;
        this.posts = posts;
        this.signInManager = signInManager;
    }

    /// <summary>
    /// Public profile page. Without an id it shows the profile of the logged-in user.
    /// </summary>
    public async Task<IActionResult> Index(string? id, int page = 1)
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

        var currentUserId = this.User.GetUserIdOrNull();
        var counts = await this.follows.GetCountsAsync(id);

        this.ViewBag.Followers = counts.Followers;
        this.ViewBag.Following = counts.Following;
        this.ViewBag.IsFollowing = currentUserId is not null && await this.follows.IsFollowingAsync(currentUserId, id);
        this.ViewBag.Posts = await this.posts.GetByAuthorAsync(id, currentUserId, page, PostsController.PageSize);

        return this.View(profile);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Follow(string id)
    {
        await this.follows.FollowAsync(this.User.GetUserId(), id);
        return this.RedirectToAction(nameof(this.Index), new { id });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Unfollow(string id)
    {
        await this.follows.UnfollowAsync(this.User.GetUserId(), id);
        return this.RedirectToAction(nameof(this.Index), new { id });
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

        // The display name is stored in the login cookie, so the cookie is refreshed
        var user = await this.signInManager.UserManager.GetUserAsync(this.User);
        if (user is not null)
        {
            await this.signInManager.RefreshSignInAsync(user);
        }

        this.TempData["Success"] = "Профилът е обновен.";
        return this.RedirectToAction(nameof(this.Index));
    }
}

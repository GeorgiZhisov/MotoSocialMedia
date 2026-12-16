using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MotoGrid.Services.Motorcycles;
using MotoGrid.Services.Posts;
using MotoGrid.Services.Posts.Models;
using MotoGrid.Web.Infrastructure;

namespace MotoGrid.Web.Controllers;

/// <summary>
/// The social feed: posts, likes and comments.
/// </summary>
[Authorize]
public class PostsController : Controller
{
    public const int PageSize = 10;

    // 10 files of up to 50 MB each
    private const long MaxUploadBytes = 510L * 1024 * 1024;

    private readonly IPostService posts;
    private readonly IMotorcycleService motorcycles;

    public PostsController(IPostService posts, IMotorcycleService motorcycles)
    {
        this.posts = posts;
        this.motorcycles = motorcycles;
    }

    /// <summary>Feed: posts of the people the user follows and their own posts.</summary>
    public async Task<IActionResult> Index(int page = 1)
    {
        var feed = await this.posts.GetFeedAsync(this.User.GetUserId(), page, PageSize);
        return this.View(feed);
    }

    /// <summary>All posts - also available to guests.</summary>
    [AllowAnonymous]
    public async Task<IActionResult> Explore(int page = 1)
    {
        var all = await this.posts.GetAllAsync(this.User.GetUserIdOrNull(), page, PageSize);
        return this.View(all);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var details = await this.posts.GetDetailsAsync(id, this.User.GetUserIdOrNull());
        if (details is null)
        {
            return this.NotFound();
        }

        return this.View(details);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await this.LoadGarageAsync();
        return this.View(new PostFormModel());
    }

    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Create(PostFormModel input)
    {
        if (!this.ModelState.IsValid)
        {
            await this.LoadGarageAsync();
            return this.View(input);
        }

        var id = await this.posts.CreateAsync(input, this.User.GetUserId());
        this.TempData["Success"] = "Публикацията е споделена.";
        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await this.posts.DeleteAsync(id, this.User.GetUserId(), this.User.CanModerate());
        if (!deleted)
        {
            return this.NotFound();
        }

        this.TempData["Success"] = "Публикацията е изтрита.";
        return this.RedirectToAction(nameof(this.Index));
    }

    /// <summary>
    /// Likes / unlikes a post. Returns JSON for JavaScript requests,
    /// otherwise redirects back to the page the user came from.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Like(int id, string? returnUrl)
    {
        var result = await this.posts.ToggleLikeAsync(id, this.User.GetUserId());
        if (result is null)
        {
            return this.NotFound();
        }

        if (this.Request.Headers.Accept.ToString().Contains("application/json"))
        {
            return this.Json(new { liked = result.IsLiked, count = result.LikesCount });
        }

        return this.LocalRedirectOrDetails(returnUrl, id);
    }

    [HttpPost]
    public async Task<IActionResult> Comment(int id, CommentFormModel input)
    {
        if (!this.ModelState.IsValid)
        {
            this.TempData["Error"] = this.ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return this.RedirectToAction(nameof(this.Details), new { id });
        }

        var commentId = await this.posts.AddCommentAsync(id, this.User.GetUserId(), input.Content);
        if (commentId is null)
        {
            return this.NotFound();
        }

        return this.Redirect(this.Url.Action(nameof(this.Details), new { id }) + $"#comment-{commentId}");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteComment(int id)
    {
        var postId = await this.posts.DeleteCommentAsync(id, this.User.GetUserId(), this.User.CanModerate());
        if (postId is null)
        {
            return this.NotFound();
        }

        return this.Redirect(this.Url.Action(nameof(this.Details), new { id = postId }) + "#comments");
    }

    private IActionResult LocalRedirectOrDetails(string? returnUrl, int id) =>
        !string.IsNullOrEmpty(returnUrl) && this.Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl)
            : this.RedirectToAction(nameof(this.Details), new { id });

    private async Task LoadGarageAsync()
    {
        var garage = await this.motorcycles.GetGarageAsync(this.User.GetUserId());
        this.ViewBag.Motorcycles = new SelectList(garage, "Id", "FullName");
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Listings;
using MotoGrid.Services.Listings.Models;
using MotoGrid.Web.Infrastructure;

namespace MotoGrid.Web.Controllers;

/// <summary>
/// The marketplace: search, view, create and manage listings.
/// </summary>
[Authorize]
public class MarketplaceController : Controller
{
    public const int PageSize = 12;

    // 10 images of up to 50 MB each
    private const long MaxUploadBytes = 510L * 1024 * 1024;

    private readonly IListingService listings;

    public MarketplaceController(IListingService listings)
    {
        this.listings = listings;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index([FromQuery] ListingSearchModel search)
    {
        this.ViewBag.Search = search;
        this.ViewBag.Categories = await this.listings.GetCategoriesAsync();

        var result = await this.listings.SearchAsync(search, PageSize);
        return this.View(result);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var listing = await this.listings.GetDetailsAsync(id);
        if (listing is null)
        {
            return this.NotFound();
        }

        // The seller's own visits are not counted
        if (listing.SellerId != this.User.GetUserIdOrNull())
        {
            await this.listings.IncrementViewsAsync(id);
            listing.ViewsCount++;
        }

        return this.View(listing);
    }

    public async Task<IActionResult> Mine()
    {
        var mine = await this.listings.GetBySellerAsync(this.User.GetUserId());
        return this.View(mine);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await this.LoadCategoriesAsync();
        return this.View(new ListingFormModel { Condition = ListingCondition.Used });
    }

    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Create(ListingFormModel input)
    {
        await this.ValidateCategoryAsync(input);
        if (!this.ModelState.IsValid)
        {
            await this.LoadCategoriesAsync();
            return this.View(input);
        }

        var id = await this.listings.CreateAsync(input, this.User.GetUserId());
        this.TempData["Success"] = "Обявата е публикувана.";
        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await this.listings.GetForEditAsync(id, this.User.GetUserId());
        if (model is null)
        {
            return this.NotFound();
        }

        await this.LoadCategoriesAsync();
        return this.View(model);
    }

    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Edit(int id, ListingFormModel input)
    {
        var saved = await this.listings.GetForEditAsync(id, this.User.GetUserId());
        if (saved is null)
        {
            return this.NotFound();
        }

        // The saved images are not posted back with the form, so they are loaded again
        input.ExistingImages = saved.ExistingImages;
        var remaining = input.ExistingImages.Count(i => !input.RemoveImageIds.Contains(i.Id));
        if (remaining + input.Images.Count > ListingFormModel.MaxImages)
        {
            this.ModelState.AddModelError(nameof(input.Images), $"Обявата може да има най-много {ListingFormModel.MaxImages} снимки.");
        }

        await this.ValidateCategoryAsync(input);
        if (!this.ModelState.IsValid)
        {
            await this.LoadCategoriesAsync();
            return this.View(input);
        }

        await this.listings.UpdateAsync(id, input, this.User.GetUserId());
        this.TempData["Success"] = "Обявата е обновена.";
        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Status(int id, ListingStatus status)
    {
        var changed = await this.listings.ChangeStatusAsync(id, status, this.User.GetUserId());
        if (!changed)
        {
            return this.NotFound();
        }

        this.TempData["Success"] = $"Обявата е отбелязана като „{status.GetDisplayName().ToLower()}“.";
        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await this.listings.DeleteAsync(id, this.User.GetUserId(), this.User.CanModerate());
        if (!deleted)
        {
            return this.NotFound();
        }

        this.TempData["Success"] = "Обявата е изтрита.";
        return this.RedirectToAction(nameof(this.Mine));
    }

    /// <summary>
    /// Checks that the category exists and, for motorcycles, that the vehicle specifications are filled in.
    /// </summary>
    private async Task ValidateCategoryAsync(ListingFormModel input)
    {
        var isVehicle = await this.listings.IsVehicleCategoryAsync(input.CategoryId);
        if (isVehicle is null)
        {
            if (this.ModelState.GetFieldValidationState(nameof(input.CategoryId)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            {
                this.ModelState.AddModelError(nameof(input.CategoryId), "Изберете категория.");
            }

            return;
        }

        if (isVehicle.Value)
        {
            foreach (var error in input.ValidateVehicleSpecs())
            {
                this.ModelState.AddModelError(error.MemberNames.First(), error.ErrorMessage!);
            }
        }
    }

    private async Task LoadCategoriesAsync() =>
        this.ViewBag.Categories = await this.listings.GetCategoriesAsync();
}

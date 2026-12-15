using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MotoGrid.Services.Motorcycles;
using MotoGrid.Services.Motorcycles.Models;
using MotoGrid.Web.Infrastructure;

namespace MotoGrid.Web.Controllers;

/// <summary>
/// The user's garage: list, add, edit and delete motorcycles.
/// Only logged-in users have access, and a user can change only their own motorcycles.
/// </summary>
[Authorize]
public class GarageController : Controller
{
    private readonly IMotorcycleService motorcycles;

    public GarageController(IMotorcycleService motorcycles)
    {
        this.motorcycles = motorcycles;
    }

    public async Task<IActionResult> Index()
    {
        var garage = await this.motorcycles.GetGarageAsync(this.User.GetUserId());
        return this.View(garage);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var motorcycle = await this.motorcycles.GetByIdAsync(id);
        if (motorcycle is null)
        {
            return this.NotFound();
        }

        return this.View(motorcycle);
    }

    [HttpGet]
    public IActionResult Add() => this.View(new MotorcycleFormModel());

    [HttpPost]
    public async Task<IActionResult> Add(MotorcycleFormModel input)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(input);
        }

        var id = await this.motorcycles.CreateAsync(input, this.User.GetUserId());
        this.TempData["Success"] = "Мотоциклетът е добавен в гаража.";
        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await this.motorcycles.GetForEditAsync(id, this.User.GetUserId());
        if (model is null)
        {
            return this.NotFound();
        }

        return this.View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, MotorcycleFormModel input)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(input);
        }

        var updated = await this.motorcycles.UpdateAsync(id, input, this.User.GetUserId());
        if (!updated)
        {
            return this.NotFound();
        }

        this.TempData["Success"] = "Промените са запазени.";
        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await this.motorcycles.DeleteAsync(id, this.User.GetUserId());
        if (!deleted)
        {
            return this.NotFound();
        }

        this.TempData["Success"] = "Мотоциклетът е премахнат от гаража.";
        return this.RedirectToAction(nameof(this.Index));
    }
}

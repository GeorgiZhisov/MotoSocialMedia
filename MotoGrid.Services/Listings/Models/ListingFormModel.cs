using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Storage;

using static MotoGrid.Common.Constants.ValidationConstants.Listing;
using MotorcycleLimits = MotoGrid.Common.Constants.ValidationConstants.Motorcycle;

namespace MotoGrid.Services.Listings.Models;

/// <summary>
/// Data from the "new / edit listing" form.
/// The vehicle fields are required only for the "Motorcycles" category - see <see cref="ValidateVehicleSpecs"/>.
/// </summary>
public class ListingFormModel : IValidatableObject
{
    public const int MaxImages = 10;

    [Display(Name = "Категория")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете категория.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Заглавието е задължително.")]
    [StringLength(TitleMaxLength, MinimumLength = TitleMinLength, ErrorMessage = "Заглавието трябва да е между {2} и {1} символа.")]
    [Display(Name = "Заглавие")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Описанието е задължително.")]
    [StringLength(DescriptionMaxLength, MinimumLength = DescriptionMinLength, ErrorMessage = "Описанието трябва да е между {2} и {1} символа.")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведете цена.")]
    [Range(typeof(decimal), MinPrice, MaxPrice, ErrorMessage = "Цената трябва да е между 0,01 и 10 000 000 €.",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Цена (€)")]
    public decimal? Price { get; set; }

    [EnumDataType(typeof(ListingCondition), ErrorMessage = "Изберете състояние.")]
    [Display(Name = "Състояние")]
    public ListingCondition Condition { get; set; }

    [Required(ErrorMessage = "Градът е задължителен.")]
    [StringLength(CityMaxLength, ErrorMessage = "Градът трябва да е до {1} символа.")]
    [Display(Name = "Град")]
    public string City { get; set; } = string.Empty;

    // ---- Vehicle specifications ----

    [StringLength(MotorcycleLimits.MakeMaxLength, ErrorMessage = "Марката трябва да е до {1} символа.")]
    [Display(Name = "Марка")]
    public string? Make { get; set; }

    [StringLength(MotorcycleLimits.ModelMaxLength, ErrorMessage = "Моделът трябва да е до {1} символа.")]
    [Display(Name = "Модел")]
    public string? Model { get; set; }

    [Display(Name = "Година")]
    public int? Year { get; set; }

    [Range(0, MaxMileageKm, ErrorMessage = "Пробегът трябва да е между {1} и {2} км.")]
    [Display(Name = "Пробег (км)")]
    public int? MileageKm { get; set; }

    [Range(MotorcycleLimits.MinEngineCc, MotorcycleLimits.MaxEngineCc, ErrorMessage = "Кубатурата трябва да е между {1} и {2} куб. см.")]
    [Display(Name = "Кубатура (куб. см)")]
    public int? EngineCc { get; set; }

    [EnumDataType(typeof(MotorcycleCategory), ErrorMessage = "Изберете вид мотоциклет.")]
    [Display(Name = "Вид мотоциклет")]
    public MotorcycleCategory? MotorcycleCategory { get; set; }

    [StringLength(MotorcycleLimits.DescriptionMaxLength, ErrorMessage = "Текстът трябва да е до {1} символа.")]
    [Display(Name = "Модификации")]
    public string? Modifications { get; set; }

    // ---- Images ----

    [Display(Name = "Снимки")]
    public List<IFormFile> Images { get; set; } = [];

    /// <summary>Images that are already saved (edit page).</summary>
    public List<ListingImageViewModel> ExistingImages { get; set; } = [];

    /// <summary>Ids of saved images the user wants to remove (edit page).</summary>
    public List<int> RemoveImageIds { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.Year is int year && (year < MotorcycleLimits.MinYear || year > DateTime.UtcNow.Year + 1))
        {
            yield return new ValidationResult(
                $"Годината трябва да е между {MotorcycleLimits.MinYear} и {DateTime.UtcNow.Year + 1}.", [nameof(this.Year)]);
        }

        if (this.Images.Any(i => !FileTypes.IsImage(i.FileName)))
        {
            yield return new ValidationResult("Позволени са само снимки (.jpg, .png, .webp, .gif).", [nameof(this.Images)]);
        }

        var total = this.ExistingImages.Count(i => !this.RemoveImageIds.Contains(i.Id)) + this.Images.Count;
        if (total > MaxImages)
        {
            yield return new ValidationResult($"Обявата може да има най-много {MaxImages} снимки.", [nameof(this.Images)]);
        }
    }

    /// <summary>
    /// Checks that the vehicle specifications are filled in. Called by the controller
    /// when the selected category is "Motorcycles" (this needs a database lookup).
    /// </summary>
    public IEnumerable<ValidationResult> ValidateVehicleSpecs()
    {
        if (string.IsNullOrWhiteSpace(this.Make))
        {
            yield return new ValidationResult("Марката е задължителна за мотоциклет.", [nameof(this.Make)]);
        }

        if (string.IsNullOrWhiteSpace(this.Model))
        {
            yield return new ValidationResult("Моделът е задължителен за мотоциклет.", [nameof(this.Model)]);
        }

        if (this.Year is null)
        {
            yield return new ValidationResult("Годината е задължителна за мотоциклет.", [nameof(this.Year)]);
        }

        if (this.MileageKm is null)
        {
            yield return new ValidationResult("Пробегът е задължителен за мотоциклет.", [nameof(this.MileageKm)]);
        }

        if (this.EngineCc is null)
        {
            yield return new ValidationResult("Кубатурата е задължителна за мотоциклет.", [nameof(this.EngineCc)]);
        }

        if (this.MotorcycleCategory is null)
        {
            yield return new ValidationResult("Изберете вид мотоциклет.", [nameof(this.MotorcycleCategory)]);
        }
    }
}

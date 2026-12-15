using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using MotoGrid.Data.Models.Enums;

using static MotoGrid.Common.Constants.ValidationConstants.Motorcycle;

namespace MotoGrid.Services.Motorcycles.Models;

/// <summary>
/// Data from the "add / edit motorcycle" form.
/// </summary>
public class MotorcycleFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Марката е задължителна.")]
    [StringLength(MakeMaxLength, ErrorMessage = "Марката трябва да е до {1} символа.")]
    [Display(Name = "Марка")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "Моделът е задължителен.")]
    [StringLength(ModelMaxLength, ErrorMessage = "Моделът трябва да е до {1} символа.")]
    [Display(Name = "Модел")]
    public string Model { get; set; } = string.Empty;

    [Display(Name = "Година")]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Range(MinEngineCc, MaxEngineCc, ErrorMessage = "Кубатурата трябва да е между {1} и {2} куб. см.")]
    [Display(Name = "Кубатура (куб. см)")]
    public int EngineCc { get; set; }

    [EnumDataType(typeof(MotorcycleCategory), ErrorMessage = "Изберете категория.")]
    [Display(Name = "Категория")]
    public MotorcycleCategory Category { get; set; }

    [StringLength(NicknameMaxLength, ErrorMessage = "Прякорът трябва да е до {1} символа.")]
    [Display(Name = "Прякор")]
    public string? Nickname { get; set; }

    [StringLength(DescriptionMaxLength, ErrorMessage = "Описанието трябва да е до {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Снимка")]
    public IFormFile? Image { get; set; }

    /// <summary>The current image, shown on the edit page.</summary>
    public string? ImageUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var maxYear = DateTime.UtcNow.Year + 1;
        if (this.Year < MinYear || this.Year > maxYear)
        {
            yield return new ValidationResult(
                $"Годината трябва да е между {MinYear} и {maxYear}.",
                [nameof(this.Year)]);
        }

        if (this.Image is not null && !MotoGrid.Services.Storage.FileTypes.IsImage(this.Image.FileName))
        {
            yield return new ValidationResult(
                "Позволени са само снимки (.jpg, .jpeg, .png, .webp, .gif).",
                [nameof(this.Image)]);
        }
    }
}

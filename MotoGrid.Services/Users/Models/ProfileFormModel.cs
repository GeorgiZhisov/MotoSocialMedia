using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using MotoGrid.Services.Storage;

using static MotoGrid.Common.Constants.ValidationConstants.User;

namespace MotoGrid.Services.Users.Models;

/// <summary>
/// Data from the "edit profile" form.
/// </summary>
public class ProfileFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(DisplayNameMaxLength, MinimumLength = DisplayNameMinLength, ErrorMessage = "Името трябва да е между {2} и {1} символа.")]
    [Display(Name = "Име, което виждат другите")]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(CityMaxLength, ErrorMessage = "Градът трябва да е до {1} символа.")]
    [Display(Name = "Град")]
    public string? City { get; set; }

    [StringLength(BioMaxLength, ErrorMessage = "Текстът трябва да е до {1} символа.")]
    [Display(Name = "За мен")]
    public string? Bio { get; set; }

    [Display(Name = "Профилна снимка")]
    public IFormFile? Avatar { get; set; }

    public string? AvatarUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.Avatar is not null && !FileTypes.IsImage(this.Avatar.FileName))
        {
            yield return new ValidationResult(
                "Позволени са само снимки (.jpg, .jpeg, .png, .webp, .gif).",
                [nameof(this.Avatar)]);
        }
    }
}

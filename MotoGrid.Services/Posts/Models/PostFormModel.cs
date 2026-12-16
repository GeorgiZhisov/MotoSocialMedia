using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using MotoGrid.Services.Storage;

using static MotoGrid.Common.Constants.ValidationConstants.Post;

namespace MotoGrid.Services.Posts.Models;

/// <summary>
/// Data from the "new post" form.
/// </summary>
public class PostFormModel : IValidatableObject
{
    public const int MaxFiles = 10;

    [Required(ErrorMessage = "Напишете текст на публикацията.")]
    [StringLength(ContentMaxLength, ErrorMessage = "Текстът трябва да е до {1} символа.")]
    [Display(Name = "Текст")]
    public string Content { get; set; } = string.Empty;

    [StringLength(LocationMaxLength, ErrorMessage = "Мястото трябва да е до {1} символа.")]
    [Display(Name = "Място")]
    public string? Location { get; set; }

    [Display(Name = "Мотоциклет от гаража")]
    public int? MotorcycleId { get; set; }

    [Display(Name = "Снимки и видеа")]
    public List<IFormFile> Files { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.Files.Count > MaxFiles)
        {
            yield return new ValidationResult($"Може да качите най-много {MaxFiles} файла.", [nameof(this.Files)]);
        }

        if (this.Files.Any(f => !FileTypes.IsImage(f.FileName) && !FileTypes.IsVideo(f.FileName)))
        {
            yield return new ValidationResult(
                "Позволени са само снимки (.jpg, .png, .webp, .gif) и видеа (.mp4, .webm).",
                [nameof(this.Files)]);
        }
    }
}

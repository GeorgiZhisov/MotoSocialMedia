namespace MotoGrid.Services.Storage;

/// <summary>
/// Groups of allowed file extensions.
/// </summary>
public static class FileTypes
{
    public static readonly IReadOnlySet<string> ImageExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    public static readonly IReadOnlySet<string> VideoExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mp4", ".webm" };

    public static bool IsImage(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && ImageExtensions.Contains(Path.GetExtension(fileName));

    public static bool IsVideo(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && VideoExtensions.Contains(Path.GetExtension(fileName));
}

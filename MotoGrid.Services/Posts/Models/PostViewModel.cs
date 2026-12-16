using MotoGrid.Data.Models.Enums;

namespace MotoGrid.Services.Posts.Models;

public class PostViewModel
{
    public int Id { get; set; }

    public string Content { get; set; } = null!;

    public string? Location { get; set; }

    public DateTime CreatedOn { get; set; }

    public string AuthorId { get; set; } = null!;

    public string AuthorName { get; set; } = null!;

    public string? AuthorAvatarUrl { get; set; }

    public int? MotorcycleId { get; set; }

    public string? MotorcycleName { get; set; }

    public IReadOnlyList<PostMediaViewModel> Media { get; set; } = [];

    public int LikesCount { get; set; }

    public int CommentsCount { get; set; }

    /// <summary>True if the current user has liked the post.</summary>
    public bool IsLiked { get; set; }
}

public class PostMediaViewModel
{
    public string Url { get; set; } = null!;

    public MediaType Type { get; set; }
}

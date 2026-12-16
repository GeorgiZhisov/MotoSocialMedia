using System.ComponentModel.DataAnnotations;

using static MotoGrid.Common.Constants.ValidationConstants.Post;

namespace MotoGrid.Services.Posts.Models;

public class CommentViewModel
{
    public int Id { get; set; }

    public string Content { get; set; } = null!;

    public DateTime CreatedOn { get; set; }

    public string AuthorId { get; set; } = null!;

    public string AuthorName { get; set; } = null!;

    public string? AuthorAvatarUrl { get; set; }
}

public class CommentFormModel
{
    [Required(ErrorMessage = "Коментарът не може да е празен.")]
    [StringLength(CommentMaxLength, ErrorMessage = "Коментарът трябва да е до {1} символа.")]
    public string Content { get; set; } = string.Empty;
}

public class PostDetailsViewModel
{
    public PostViewModel Post { get; set; } = null!;

    public IReadOnlyList<CommentViewModel> Comments { get; set; } = [];
}

/// <summary>Result of liking / unliking a post.</summary>
public record LikeResult(bool IsLiked, int LikesCount);

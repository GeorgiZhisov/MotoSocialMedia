using MotoGrid.Services.Common;
using MotoGrid.Services.Posts.Models;

namespace MotoGrid.Services.Posts;

/// <summary>
/// Business logic for posts, likes and comments.
/// </summary>
public interface IPostService
{
    /// <summary>Posts of the users the current user follows, plus their own posts, newest first.</summary>
    Task<PagedList<PostViewModel>> GetFeedAsync(string currentUserId, int page, int pageSize);

    /// <summary>All posts, newest first.</summary>
    Task<PagedList<PostViewModel>> GetAllAsync(string? currentUserId, int page, int pageSize);

    Task<PagedList<PostViewModel>> GetByAuthorAsync(string authorId, string? currentUserId, int page, int pageSize);

    Task<PostDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId);

    Task<int> CreateAsync(PostFormModel model, string authorId);

    /// <param name="canModerate">True for moderators and administrators - they may delete any post.</param>
    /// <returns>False if the post does not exist or the user is not allowed to delete it.</returns>
    Task<bool> DeleteAsync(int id, string userId, bool canModerate);

    /// <summary>Likes the post, or removes the like if the user has already liked it.</summary>
    /// <returns>Null if the post does not exist.</returns>
    Task<LikeResult?> ToggleLikeAsync(int postId, string userId);

    /// <returns>The id of the new comment, or null if the post does not exist.</returns>
    Task<int?> AddCommentAsync(int postId, string userId, string content);

    /// <returns>The id of the post of the deleted comment, or null if it was not deleted.</returns>
    Task<int?> DeleteCommentAsync(int commentId, string userId, bool canModerate);
}

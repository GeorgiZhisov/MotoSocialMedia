using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MotoGrid.Data;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Common;
using MotoGrid.Services.Posts.Models;
using MotoGrid.Services.Storage;

namespace MotoGrid.Services.Posts;

public class PostService : IPostService
{
    private const string MediaFolder = "posts";

    private readonly ApplicationDbContext db;
    private readonly IFileStorage fileStorage;

    public PostService(ApplicationDbContext db, IFileStorage fileStorage)
    {
        this.db = db;
        this.fileStorage = fileStorage;
    }

    public Task<PagedList<PostViewModel>> GetFeedAsync(string currentUserId, int page, int pageSize)
    {
        var followedIds = this.db.Follows
            .Where(f => f.FollowerId == currentUserId)
            .Select(f => f.FolloweeId);

        var query = this.VisiblePosts()
            .Where(p => p.AuthorId == currentUserId || followedIds.Contains(p.AuthorId));

        return this.ToPagedListAsync(query, currentUserId, page, pageSize);
    }

    public Task<PagedList<PostViewModel>> GetAllAsync(string? currentUserId, int page, int pageSize) =>
        this.ToPagedListAsync(this.VisiblePosts(), currentUserId, page, pageSize);

    public Task<PagedList<PostViewModel>> GetByAuthorAsync(string authorId, string? currentUserId, int page, int pageSize) =>
        this.ToPagedListAsync(this.VisiblePosts().Where(p => p.AuthorId == authorId), currentUserId, page, pageSize);

    public async Task<PostDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId)
    {
        var post = await this.VisiblePosts()
            .Where(p => p.Id == id)
            .Select(ToViewModel(currentUserId))
            .FirstOrDefaultAsync();

        if (post is null)
        {
            return null;
        }

        var comments = await this.db.Comments
            .AsNoTracking()
            .Where(c => c.PostId == id && !c.IsDeleted)
            .OrderBy(c => c.CreatedOn)
            .Select(c => new CommentViewModel
            {
                Id = c.Id,
                Content = c.Content,
                CreatedOn = c.CreatedOn,
                AuthorId = c.AuthorId,
                AuthorName = c.Author.DisplayName,
                AuthorAvatarUrl = c.Author.AvatarUrl,
            })
            .ToListAsync();

        return new PostDetailsViewModel { Post = post, Comments = comments };
    }

    public async Task<int> CreateAsync(PostFormModel model, string authorId)
    {
        var post = new Post
        {
            AuthorId = authorId,
            Content = model.Content.Trim(),
            Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim(),
        };

        // The motorcycle can be linked only if it is in the author's own garage
        if (model.MotorcycleId is int motorcycleId &&
            await this.db.Motorcycles.AnyAsync(m => m.Id == motorcycleId && m.OwnerId == authorId && !m.IsDeleted))
        {
            post.MotorcycleId = motorcycleId;
        }

        var order = 0;
        foreach (var file in model.Files.Take(PostFormModel.MaxFiles))
        {
            await using var stream = file.OpenReadStream();
            var url = await this.fileStorage.SaveAsync(stream, file.FileName, MediaFolder);

            post.Media.Add(new Media
            {
                Url = url,
                Type = FileTypes.IsVideo(file.FileName) ? MediaType.Video : MediaType.Image,
                Order = order++,
            });
        }

        this.db.Posts.Add(post);
        await this.db.SaveChangesAsync();

        return post.Id;
    }

    public async Task<bool> DeleteAsync(int id, string userId, bool canModerate)
    {
        var post = await this.db.Posts.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (post is null || (post.AuthorId != userId && !canModerate))
        {
            return false;
        }

        post.IsDeleted = true;
        post.DeletedOn = DateTime.UtcNow;
        await this.db.SaveChangesAsync();
        return true;
    }

    public async Task<LikeResult?> ToggleLikeAsync(int postId, string userId)
    {
        if (!await this.VisiblePosts().AnyAsync(p => p.Id == postId))
        {
            return null;
        }

        var like = await this.db.PostLikes.FindAsync(postId, userId);
        if (like is null)
        {
            this.db.PostLikes.Add(new PostLike { PostId = postId, UserId = userId, CreatedOn = DateTime.UtcNow });
        }
        else
        {
            this.db.PostLikes.Remove(like);
        }

        await this.db.SaveChangesAsync();

        var count = await this.db.PostLikes.CountAsync(l => l.PostId == postId);
        return new LikeResult(like is null, count);
    }

    public async Task<int?> AddCommentAsync(int postId, string userId, string content)
    {
        if (string.IsNullOrWhiteSpace(content) || !await this.VisiblePosts().AnyAsync(p => p.Id == postId))
        {
            return null;
        }

        var comment = new Comment { PostId = postId, AuthorId = userId, Content = content.Trim() };
        this.db.Comments.Add(comment);
        await this.db.SaveChangesAsync();

        return comment.Id;
    }

    public async Task<int?> DeleteCommentAsync(int commentId, string userId, bool canModerate)
    {
        var comment = await this.db.Comments.FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted);
        if (comment is null || (comment.AuthorId != userId && !canModerate))
        {
            return null;
        }

        comment.IsDeleted = true;
        comment.DeletedOn = DateTime.UtcNow;
        await this.db.SaveChangesAsync();
        return comment.PostId;
    }

    private static Expression<Func<Post, PostViewModel>> ToViewModel(string? currentUserId) =>
        p => new PostViewModel
        {
            Id = p.Id,
            Content = p.Content,
            Location = p.Location,
            CreatedOn = p.CreatedOn,
            AuthorId = p.AuthorId,
            AuthorName = p.Author.DisplayName,
            AuthorAvatarUrl = p.Author.AvatarUrl,
            MotorcycleId = p.MotorcycleId,
            MotorcycleName = p.Motorcycle == null ? null : p.Motorcycle.Make + " " + p.Motorcycle.Model,
            Media = p.Media
                .Where(m => !m.IsDeleted)
                .OrderBy(m => m.Order)
                .Select(m => new PostMediaViewModel { Url = m.Url, Type = m.Type })
                .ToList(),
            LikesCount = p.Likes.Count,
            CommentsCount = p.Comments.Count(c => !c.IsDeleted),
            IsLiked = currentUserId != null && p.Likes.Any(l => l.UserId == currentUserId),
        };

    private IQueryable<Post> VisiblePosts() =>
        this.db.Posts.AsNoTracking().Where(p => !p.IsDeleted && !p.Author.IsDeleted);

    private async Task<PagedList<PostViewModel>> ToPagedListAsync(IQueryable<Post> query, string? currentUserId, int page, int pageSize)
    {
        page = PagedList<PostViewModel>.NormalizePage(page);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.CreatedOn)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToViewModel(currentUserId))
            .ToListAsync();

        return new PagedList<PostViewModel>(items, page, pageSize, total);
    }
}

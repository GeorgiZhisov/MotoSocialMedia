using Moq;
using MotoGrid.Data;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Posts;
using MotoGrid.Services.Posts.Models;
using MotoGrid.Services.Storage;
using MotoGrid.Tests.Common;

namespace MotoGrid.Tests.Services;

public class PostServiceTests
{
    private readonly Mock<IFileStorage> fileStorage = new();

    public PostServiceTests()
    {
        this.fileStorage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), "posts", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream _, string name, string _, CancellationToken _) => "/uploads/posts/" + name);
    }

    private PostService Service(ApplicationDbContext db) => new(db, this.fileStorage.Object);

    private static async Task<int> AddPostAsync(ApplicationDbContext db, string authorId, string content = "Hello", DateTime? createdOn = null)
    {
        var post = new Post { AuthorId = authorId, Content = content, CreatedOn = createdOn ?? DateTime.UtcNow };
        db.Posts.Add(post);
        await db.SaveChangesAsync();
        return post.Id;
    }

    [Fact]
    public async Task CreateAsync_WithFiles_SavesMediaInOrderWithCorrectType()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);

        var id = await this.Service(db).CreateAsync(new PostFormModel
        {
            Content = "  Първа разходка за сезона  ",
            Location = "Витоша",
            Files = [TestFiles.Create("a.jpg"), TestFiles.Create("b.mp4")],
        }, user.Id);

        var post = (await this.Service(db).GetDetailsAsync(id, user.Id))!.Post;
        Assert.Equal("Първа разходка за сезона", post.Content);
        Assert.Equal(2, post.Media.Count);
        Assert.Equal(MediaType.Image, post.Media[0].Type);
        Assert.Equal(MediaType.Video, post.Media[1].Type);
        Assert.Equal("/uploads/posts/a.jpg", post.Media[0].Url);
    }

    [Fact]
    public async Task CreateAsync_MotorcycleOfAnotherUser_IsNotLinked()
    {
        await using var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db, "author");
        var other = await TestDb.AddUserAsync(db, "other");
        var bike = new Motorcycle { Make = "Ducati", Model = "Monster", Year = 2020, EngineCc = 937, Category = MotorcycleCategory.Naked, OwnerId = other.Id };
        db.Motorcycles.Add(bike);
        await db.SaveChangesAsync();

        var id = await this.Service(db).CreateAsync(new PostFormModel { Content = "x", MotorcycleId = bike.Id }, author.Id);

        Assert.Null((await db.Posts.FindAsync(id))!.MotorcycleId);
    }

    [Fact]
    public async Task CreateAsync_OwnMotorcycle_IsLinked()
    {
        await using var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db);
        var bike = new Motorcycle { Make = "Ducati", Model = "Monster", Year = 2020, EngineCc = 937, Category = MotorcycleCategory.Naked, OwnerId = author.Id };
        db.Motorcycles.Add(bike);
        await db.SaveChangesAsync();

        var id = await this.Service(db).CreateAsync(new PostFormModel { Content = "x", MotorcycleId = bike.Id }, author.Id);

        var post = (await this.Service(db).GetDetailsAsync(id, null))!.Post;
        Assert.Equal("Ducati Monster", post.MotorcycleName);
    }

    [Fact]
    public async Task GetFeedAsync_ReturnsOwnAndFollowedPostsOnly_NewestFirst()
    {
        await using var db = TestDb.Create();
        var me = await TestDb.AddUserAsync(db, "me");
        var friend = await TestDb.AddUserAsync(db, "friend");
        var stranger = await TestDb.AddUserAsync(db, "stranger");
        db.Follows.Add(new Follow { FollowerId = me.Id, FolloweeId = friend.Id });
        await db.SaveChangesAsync();
        await AddPostAsync(db, me.Id, "mine", DateTime.UtcNow.AddHours(-2));
        await AddPostAsync(db, friend.Id, "friend's", DateTime.UtcNow.AddHours(-1));
        await AddPostAsync(db, stranger.Id, "stranger's");

        var feed = await this.Service(db).GetFeedAsync(me.Id, 1, 10);

        Assert.Equal(["friend's", "mine"], feed.Items.Select(p => p.Content));
    }

    [Fact]
    public async Task GetAllAsync_Paging_ReturnsCorrectPageAndTotals()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        for (var i = 1; i <= 5; i++)
        {
            await AddPostAsync(db, user.Id, $"post {i}", DateTime.UtcNow.AddMinutes(i));
        }

        var page2 = await this.Service(db).GetAllAsync(null, 2, 2);

        Assert.Equal(5, page2.TotalCount);
        Assert.Equal(3, page2.TotalPages);
        Assert.True(page2.HasPrevious);
        Assert.True(page2.HasNext);
        Assert.Equal(["post 3", "post 2"], page2.Items.Select(p => p.Content));
    }

    [Fact]
    public async Task GetAllAsync_PageBelowOne_ReturnsFirstPage()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        await AddPostAsync(db, user.Id);

        var result = await this.Service(db).GetAllAsync(null, -3, 10);

        Assert.Equal(1, result.Page);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task ToggleLikeAsync_TwiceBySameUser_LikesThenUnlikes()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var postId = await AddPostAsync(db, user.Id);
        var service = this.Service(db);

        var first = await service.ToggleLikeAsync(postId, user.Id);
        var second = await service.ToggleLikeAsync(postId, user.Id);

        Assert.Equal(new LikeResult(true, 1), first);
        Assert.Equal(new LikeResult(false, 0), second);
    }

    [Fact]
    public async Task ToggleLikeAsync_MissingPost_ReturnsNull()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);

        Assert.Null(await this.Service(db).ToggleLikeAsync(12345, user.Id));
    }

    [Fact]
    public async Task GetDetailsAsync_ShowsLikeStateCountsAndComments()
    {
        await using var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db, "author");
        var reader = await TestDb.AddUserAsync(db, "reader");
        var postId = await AddPostAsync(db, author.Id);
        var service = this.Service(db);
        await service.ToggleLikeAsync(postId, reader.Id);
        await service.AddCommentAsync(postId, reader.Id, "  Страхотен мотор!  ");

        var forReader = (await service.GetDetailsAsync(postId, reader.Id))!;
        var forAuthor = (await service.GetDetailsAsync(postId, author.Id))!;

        Assert.True(forReader.Post.IsLiked);
        Assert.False(forAuthor.Post.IsLiked);
        Assert.Equal(1, forReader.Post.LikesCount);
        Assert.Equal(1, forReader.Post.CommentsCount);
        Assert.Equal("Страхотен мотор!", Assert.Single(forReader.Comments).Content);
    }

    [Fact]
    public async Task AddCommentAsync_EmptyTextOrMissingPost_ReturnsNull()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var postId = await AddPostAsync(db, user.Id);
        var service = this.Service(db);

        Assert.Null(await service.AddCommentAsync(postId, user.Id, "   "));
        Assert.Null(await service.AddCommentAsync(99999, user.Id, "text"));
    }

    [Fact]
    public async Task DeleteAsync_ByAuthor_HidesPost()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var postId = await AddPostAsync(db, user.Id);
        var service = this.Service(db);

        Assert.True(await service.DeleteAsync(postId, user.Id, canModerate: false));
        Assert.Null(await service.GetDetailsAsync(postId, user.Id));
        Assert.Empty((await service.GetAllAsync(null, 1, 10)).Items);
    }

    [Fact]
    public async Task DeleteAsync_ByAnotherUser_IsRejected_ButModeratorCanDelete()
    {
        await using var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db, "author");
        var other = await TestDb.AddUserAsync(db, "other");
        var postId = await AddPostAsync(db, author.Id);
        var service = this.Service(db);

        Assert.False(await service.DeleteAsync(postId, other.Id, canModerate: false));
        Assert.True(await service.DeleteAsync(postId, other.Id, canModerate: true));
    }

    [Fact]
    public async Task DeleteCommentAsync_OnlyAuthorOrModerator()
    {
        await using var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db, "author");
        var other = await TestDb.AddUserAsync(db, "other");
        var postId = await AddPostAsync(db, author.Id);
        var service = this.Service(db);
        var commentId = (await service.AddCommentAsync(postId, author.Id, "мой коментар"))!.Value;

        Assert.Null(await service.DeleteCommentAsync(commentId, other.Id, canModerate: false));
        Assert.Equal(postId, await service.DeleteCommentAsync(commentId, author.Id, canModerate: false));
        Assert.Empty((await service.GetDetailsAsync(postId, null))!.Comments);
    }

    [Fact]
    public void Validate_TooManyOrWrongFiles_ReturnsErrors()
    {
        var tooMany = new PostFormModel { Content = "x", Files = Enumerable.Range(0, 11).Select(i => TestFiles.Create($"{i}.jpg")).ToList() };
        var wrongType = new PostFormModel { Content = "x", Files = [TestFiles.Create("doc.pdf")] };

        Assert.NotEmpty(tooMany.Validate(new(tooMany)));
        Assert.NotEmpty(wrongType.Validate(new(wrongType)));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MotoGrid.Data.Models;

namespace MotoGrid.Tests.Integration;

public class PostsPagesTests : IClassFixture<MotoGridWebFactory>
{
    private readonly MotoGridWebFactory factory;

    public PostsPagesTests(MotoGridWebFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task CreatePost_WithImage_AppearsOnDetailsPage()
    {
        var user = await this.factory.CreateUserAsync("poster");
        var client = this.factory.CreateClientFor(user);
        var token = await GetTokenAsync(client, "/Posts/Create");

        var image = new ByteArrayContent([1, 2, 3]);
        var form = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent("Първа разходка за сезона!"), "Content" },
            { new StringContent("Витоша"), "Location" },
            { image, "Files", "bike.jpg" },
        };
        var response = await client.PostAsync("/Posts/Create", form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = WebUtility.HtmlDecode(await client.GetStringAsync(response.Headers.Location));
        Assert.Contains("Първа разходка за сезона!", html);
        Assert.Contains("Витоша", html);
        Assert.Contains("/uploads/test.jpg", html);
    }

    [Fact]
    public async Task CreatePost_TextOnly_WithoutFiles_IsAllowed()
    {
        var user = await this.factory.CreateUserAsync("text-poster");
        var client = this.factory.CreateClientFor(user);
        var token = await GetTokenAsync(client, "/Posts/Create");

        var response = await client.PostAsync("/Posts/Create", new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent("Само текст, без снимки."), "Content" },
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task LikePost_WithJsonRequest_ReturnsNewState()
    {
        var author = await this.factory.CreateUserAsync("liked-author");
        var fan = await this.factory.CreateUserAsync("fan");
        var postId = await this.AddPostAsync(author.Id, "Вижте новия ми ауспух");
        var client = this.factory.CreateClientFor(fan);
        var token = await GetTokenAsync(client, $"/Posts/Details/{postId}");

        var request = new HttpRequestMessage(HttpMethod.Post, $"/Posts/Like/{postId}")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }),
        };
        request.Headers.Add("Accept", "application/json");
        var response = await client.SendAsync(request);
        var result = await response.Content.ReadFromJsonAsync<LikeJson>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new LikeJson(true, 1), result);
    }

    [Fact]
    public async Task CommentOnPost_ShowsCommentOnDetailsPage()
    {
        var author = await this.factory.CreateUserAsync("commented-author");
        var reader = await this.factory.CreateUserAsync("reader");
        var postId = await this.AddPostAsync(author.Id, "Кой идва в неделя?");
        var client = this.factory.CreateClientFor(reader);
        var token = await GetTokenAsync(client, $"/Posts/Details/{postId}");

        var response = await client.PostAsync($"/Posts/Comment/{postId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Content"] = "Аз идвам!",
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/Posts/Details/{postId}"));
        Assert.Contains("Аз идвам!", html);
        Assert.Contains("Коментари (1)", html);
    }

    [Fact]
    public async Task FollowUser_TheirPostsAppearInFeed()
    {
        var follower = await this.factory.CreateUserAsync("follower");
        var rider = await this.factory.CreateUserAsync("famous-rider");
        await this.AddPostAsync(rider.Id, "Пост от famous-rider");
        var client = this.factory.CreateClientFor(follower);

        var before = WebUtility.HtmlDecode(await client.GetStringAsync("/Posts"));
        var token = await GetTokenAsync(client, $"/Profile/Index/{rider.Id}");
        await client.PostAsync($"/Profile/Follow/{rider.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
        }));
        var after = WebUtility.HtmlDecode(await client.GetStringAsync("/Posts"));

        Assert.DoesNotContain("Пост от famous-rider", before);
        Assert.Contains("Пост от famous-rider", after);
    }

    [Fact]
    public async Task Explore_GuestCanSeePosts_ButNotLikeButton()
    {
        var author = await this.factory.CreateUserAsync("public-author");
        await this.AddPostAsync(author.Id, "Публичен пост");
        var client = this.factory.CreateClientFor(null);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Posts/Explore"));

        Assert.Contains("Публичен пост", html);
        Assert.DoesNotContain("js-like-form", html);
    }

    [Fact]
    public async Task DeletePost_OfAnotherUser_Returns404()
    {
        var author = await this.factory.CreateUserAsync("victim");
        var attacker = await this.factory.CreateUserAsync("attacker");
        var postId = await this.AddPostAsync(author.Id, "Не ме трий");
        var client = this.factory.CreateClientFor(attacker);
        var token = await GetTokenAsync(client, "/Posts/Explore");

        var response = await client.PostAsync($"/Posts/Delete/{postId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
        }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(await this.factory.WithDbAsync(db => db.Posts.Where(p => p.Id == postId).Select(p => p.IsDeleted).SingleAsync()));
    }

    [Fact]
    public async Task PostContent_WithScript_IsEncoded_NotExecuted()
    {
        var author = await this.factory.CreateUserAsync("xss");
        var postId = await this.AddPostAsync(author.Id, "<script>alert('xss')</script>");
        var client = this.factory.CreateClientFor(null);

        var html = await client.GetStringAsync($"/Posts/Details/{postId}");

        Assert.DoesNotContain("<script>alert('xss')</script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    private async Task<int> AddPostAsync(string authorId, string content) =>
        await this.factory.WithDbAsync(async db =>
        {
            var post = new Post { AuthorId = authorId, Content = content };
            db.Posts.Add(post);
            await db.SaveChangesAsync();
            return post.Id;
        });

    private static async Task<string> GetTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Anti-forgery token not found on {url}.");
        return match.Groups[1].Value;
    }

    private sealed record LikeJson(bool Liked, int Count);
}

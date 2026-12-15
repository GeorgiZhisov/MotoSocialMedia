using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;

namespace MotoGrid.Tests.Integration;

/// <summary>
/// Integration tests: real HTTP requests through the whole application
/// (routing, controllers, services, EF Core, Razor views).
/// </summary>
public class PagesTests : IClassFixture<MotoGridWebFactory>
{
    private readonly MotoGridWebFactory factory;

    public PagesTests(MotoGridWebFactory factory)
    {
        this.factory = factory;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Home/Privacy")]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task PublicPages_ReturnSuccess(string url)
    {
        var client = this.factory.CreateClientFor(null);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/Garage")]
    [InlineData("/Garage/Add")]
    [InlineData("/Profile")]
    [InlineData("/Profile/Edit")]
    public async Task ProtectedPages_AnonymousUser_RedirectsToLogin(string url)
    {
        var client = this.factory.CreateClientFor(null);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/Garage")]
    [InlineData("/Garage/Add")]
    [InlineData("/Profile")]
    [InlineData("/Profile/Edit")]
    public async Task ProtectedPages_LoggedInUser_ReturnSuccess(string url)
    {
        var user = await this.factory.CreateUserAsync("rider" + Guid.NewGuid().ToString("N")[..6]);
        var client = this.factory.CreateClientFor(user);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/this-page-does-not-exist")]
    [InlineData("/Garage/Details/999999")]
    [InlineData("/Profile/Index/missing-user")]
    public async Task MissingPages_ReturnCustom404Page(string url)
    {
        var client = this.factory.CreateClientFor(null);

        var response = await client.GetAsync(url);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Тази отсечка не е на картата", html);
    }

    [Fact]
    public async Task AddMotorcycle_ValidForm_SavesAndRedirectsToDetails()
    {
        var user = await this.factory.CreateUserAsync("adder");
        var client = this.factory.CreateClientFor(user);
        var token = await GetAntiforgeryTokenAsync(client, "/Garage/Add");

        var form = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent("Honda"), "Make" },
            { new StringContent("Africa Twin"), "Model" },
            { new StringContent("2020"), "Year" },
            { new StringContent("1084"), "EngineCc" },
            { new StringContent(((int)MotorcycleCategory.Adventure).ToString()), "Category" },
        };
        var response = await client.PostAsync("/Garage/Add", form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Garage/Details/", response.Headers.Location!.ToString());
        var saved = await this.factory.WithDbAsync(db => db.Motorcycles.SingleAsync(m => m.OwnerId == user.Id));
        Assert.Equal("Africa Twin", saved.Model);

        var details = WebUtility.HtmlDecode(await client.GetStringAsync(response.Headers.Location));
        Assert.Contains("Honda Africa Twin", details);
        Assert.Contains("Адвенчър", details);
    }

    [Fact]
    public async Task AddMotorcycle_InvalidForm_ShowsValidationErrors()
    {
        var user = await this.factory.CreateUserAsync("invalid");
        var client = this.factory.CreateClientFor(user);
        var token = await GetAntiforgeryTokenAsync(client, "/Garage/Add");

        var form = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent(""), "Make" },
            { new StringContent("X"), "Model" },
            { new StringContent("1800"), "Year" },
            { new StringContent("5"), "EngineCc" },
        };
        var response = await client.PostAsync("/Garage/Add", form);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Марката е задължителна.", html);
        Assert.Contains("Кубатурата трябва да е между", html);
    }

    [Fact]
    public async Task PostWithoutAntiforgeryToken_IsRejected()
    {
        var user = await this.factory.CreateUserAsync("csrf");
        var client = this.factory.CreateClientFor(user);

        var response = await client.PostAsync("/Garage/Add", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Make"] = "Honda",
            ["Model"] = "CBR",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EditMotorcycle_OfAnotherUser_Returns404()
    {
        var owner = await this.factory.CreateUserAsync("owner");
        var other = await this.factory.CreateUserAsync("other");
        var id = await this.factory.WithDbAsync(async db =>
        {
            var motorcycle = new Motorcycle
            {
                Make = "BMW", Model = "R 1250 GS", Year = 2021, EngineCc = 1254,
                Category = MotorcycleCategory.Adventure, OwnerId = owner.Id,
            };
            db.Motorcycles.Add(motorcycle);
            await db.SaveChangesAsync();
            return motorcycle.Id;
        });

        var response = await this.factory.CreateClientFor(other).GetAsync($"/Garage/Edit/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, "Anti-forgery token not found on the page.");
        return match.Groups[1].Value;
    }
}

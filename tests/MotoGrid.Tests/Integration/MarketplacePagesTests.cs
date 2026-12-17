using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;

namespace MotoGrid.Tests.Integration;

public class MarketplacePagesTests : IClassFixture<MotoGridWebFactory>
{
    private readonly MotoGridWebFactory factory;

    public MarketplacePagesTests(MotoGridWebFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Marketplace_GuestCanSearch_WithFilters()
    {
        var seller = await this.factory.CreateUserAsync("market-seller");
        var bikes = await this.CategoryIdAsync(vehicle: true);
        await this.AddListingAsync(seller.Id, bikes, "Honda CBR 600RR", 7500, 599);
        await this.AddListingAsync(seller.Id, bikes, "Honda CBR 125R", 2100, 125);
        var client = this.factory.CreateClientFor(null);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Marketplace?Query=honda+cbr&MinEngineCc=500"));

        Assert.Contains("Honda CBR 600RR", html);
        Assert.DoesNotContain("Honda CBR 125R", html);
    }

    [Fact]
    public async Task CreateMotorcycleListing_ValidForm_IsPublished()
    {
        var user = await this.factory.CreateUserAsync("new-seller");
        var client = this.factory.CreateClientFor(user);
        var bikes = await this.CategoryIdAsync(vehicle: true);
        var token = await GetTokenAsync(client, "/Marketplace/Create");

        var response = await client.PostAsync("/Marketplace/Create", new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent(bikes.ToString()), "CategoryId" },
            { new StringContent("Kawasaki Z900, 2020"), "Title" },
            { new StringContent("Един собственик, пълна сервизна история, нови гуми."), "Description" },
            { new StringContent("8900"), "Price" },
            { new StringContent(((int)ListingCondition.Used).ToString()), "Condition" },
            { new StringContent("Варна"), "City" },
            { new StringContent("Kawasaki"), "Make" },
            { new StringContent("Z900"), "Model" },
            { new StringContent("2020"), "Year" },
            { new StringContent("18000"), "MileageKm" },
            { new StringContent("948"), "EngineCc" },
            { new StringContent(((int)MotorcycleCategory.Naked).ToString()), "MotorcycleCategory" },
            { new ByteArrayContent([1, 2, 3]), "Images", "z900.jpg" },
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = WebUtility.HtmlDecode(await client.GetStringAsync(response.Headers.Location));
        Assert.Contains("Kawasaki Z900, 2020", html);
        Assert.Contains("948 куб. см", html);
        Assert.Contains("8 900 €", html.Replace('\u00A0', ' '));
    }

    [Fact]
    public async Task CreateMotorcycleListing_WithoutSpecs_ShowsErrors()
    {
        var user = await this.factory.CreateUserAsync("lazy-seller");
        var client = this.factory.CreateClientFor(user);
        var bikes = await this.CategoryIdAsync(vehicle: true);
        var token = await GetTokenAsync(client, "/Marketplace/Create");

        var response = await client.PostAsync("/Marketplace/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["CategoryId"] = bikes.ToString(),
            ["Title"] = "Продавам мотор",
            ["Description"] = "Пишете ми за повече информация.",
            ["Price"] = "1000",
            ["Condition"] = ((int)ListingCondition.Used).ToString(),
            ["City"] = "София",
        }));
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Кубатурата е задължителна за мотоциклет.", html);
        Assert.Contains("Пробегът е задължителен за мотоциклет.", html);
    }

    [Fact]
    public async Task MarkAsSold_HidesListingFromSearch()
    {
        var seller = await this.factory.CreateUserAsync("selling");
        var bikes = await this.CategoryIdAsync(vehicle: true);
        var id = await this.AddListingAsync(seller.Id, bikes, "Suzuki SV650 уникат", 5200, 645);
        var client = this.factory.CreateClientFor(seller);
        var token = await GetTokenAsync(client, $"/Marketplace/Details/{id}");

        await client.PostAsync($"/Marketplace/Status/{id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["status"] = nameof(ListingStatus.Sold),
        }));

        var search = WebUtility.HtmlDecode(await client.GetStringAsync("/Marketplace?Query=SV650"));
        var details = WebUtility.HtmlDecode(await client.GetStringAsync($"/Marketplace/Details/{id}"));
        Assert.DoesNotContain("Suzuki SV650 уникат", search);
        Assert.Contains("Продадена", details);
    }

    [Fact]
    public async Task EditListing_OfAnotherUser_Returns404()
    {
        var seller = await this.factory.CreateUserAsync("owner-seller");
        var other = await this.factory.CreateUserAsync("intruder");
        var bikes = await this.CategoryIdAsync(vehicle: true);
        var id = await this.AddListingAsync(seller.Id, bikes, "Чужда обява", 3000, 300);

        var response = await this.factory.CreateClientFor(other).GetAsync($"/Marketplace/Edit/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Details_ByVisitor_IncreasesViews()
    {
        var seller = await this.factory.CreateUserAsync("viewed-seller");
        var bikes = await this.CategoryIdAsync(vehicle: true);
        var id = await this.AddListingAsync(seller.Id, bikes, "Популярна обява", 3000, 300);

        await this.factory.CreateClientFor(null).GetAsync($"/Marketplace/Details/{id}");
        await this.factory.CreateClientFor(seller).GetAsync($"/Marketplace/Details/{id}");

        var views = await this.factory.WithDbAsync(db => db.Listings.Where(l => l.Id == id).Select(l => l.ViewsCount).SingleAsync());
        Assert.Equal(1, views); // the seller's own visit is not counted
    }

    [Fact]
    public async Task SearchQuery_WithSqlInjection_IsTreatedAsText()
    {
        var client = this.factory.CreateClientFor(null);

        var response = await client.GetAsync("/Marketplace?Query=%27%3B%20DROP%20TABLE%20Listings%3B--");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await this.factory.WithDbAsync(db => db.ListingCategories.AnyAsync()));
    }

    private Task<int> CategoryIdAsync(bool vehicle) =>
        this.factory.WithDbAsync(db => db.ListingCategories.Where(c => c.IsVehicle == vehicle).Select(c => c.Id).FirstAsync());

    private Task<int> AddListingAsync(string sellerId, int categoryId, string title, decimal price, int cc) =>
        this.factory.WithDbAsync(async db =>
        {
            var listing = new Listing
            {
                SellerId = sellerId, CategoryId = categoryId, Title = title, Description = "Описание на обявата.",
                Price = price, Condition = ListingCondition.Used, City = "София",
                Make = title.Split(' ')[0], Model = "X", Year = 2018, MileageKm = 10000, EngineCc = cc,
                MotorcycleCategory = MotorcycleCategory.Sport,
            };
            db.Listings.Add(listing);
            await db.SaveChangesAsync();
            return listing.Id;
        });

    private static async Task<string> GetTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Anti-forgery token not found on {url}.");
        return match.Groups[1].Value;
    }
}

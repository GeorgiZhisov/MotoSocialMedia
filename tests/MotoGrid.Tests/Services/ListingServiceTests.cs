using Microsoft.EntityFrameworkCore;
using Moq;
using MotoGrid.Data;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Listings;
using MotoGrid.Services.Listings.Models;
using MotoGrid.Services.Storage;
using MotoGrid.Tests.Common;

namespace MotoGrid.Tests.Services;

public class ListingServiceTests
{
    private readonly Mock<IFileStorage> fileStorage = new();

    public ListingServiceTests()
    {
        this.fileStorage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), "listings", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream _, string name, string _, CancellationToken _) => "/uploads/listings/" + name);
    }

    private ListingService Service(ApplicationDbContext db) => new(db, this.fileStorage.Object);

    private static async Task<(ListingCategory Bikes, ListingCategory Parts)> AddCategoriesAsync(ApplicationDbContext db)
    {
        var bikes = new ListingCategory { Name = "Мотоциклети", IsVehicle = true };
        var parts = new ListingCategory { Name = "Части" };
        db.ListingCategories.AddRange(bikes, parts);
        await db.SaveChangesAsync();
        return (bikes, parts);
    }

    private static ListingFormModel BikeForm(int categoryId, decimal price = 9000, int cc = 689, string city = "София", int year = 2019, int mileage = 20000) => new()
    {
        CategoryId = categoryId,
        Title = $"Yamaha MT-07 {cc}",
        Description = "Отлично състояние, винаги в гараж, редовно обслужван.",
        Price = price,
        Condition = ListingCondition.Used,
        City = city,
        Make = "Yamaha",
        Model = "MT-07",
        Year = year,
        MileageKm = mileage,
        EngineCc = cc,
        MotorcycleCategory = MotorcycleCategory.Naked,
    };

    [Fact]
    public async Task CreateAsync_WithImages_FirstImageIsCover()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, _) = await AddCategoriesAsync(db);
        var form = BikeForm(bikes.Id);
        form.Images = [TestFiles.Create("front.jpg"), TestFiles.Create("side.jpg")];

        var id = await this.Service(db).CreateAsync(form, seller.Id);

        var details = (await this.Service(db).GetDetailsAsync(id))!;
        Assert.Equal(2, details.Images.Count);
        Assert.Equal("/uploads/listings/front.jpg", details.CoverImageUrl);
        Assert.True(details.IsVehicle);
        Assert.Equal(689, details.EngineCc);
    }

    [Fact]
    public async Task CreateAsync_NonVehicleCategory_DropsVehicleSpecs()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (_, parts) = await AddCategoriesAsync(db);

        var id = await this.Service(db).CreateAsync(BikeForm(parts.Id), seller.Id);

        var listing = await db.Listings.SingleAsync(l => l.Id == id);
        Assert.Null(listing.Make);
        Assert.Null(listing.EngineCc);
        Assert.Null(listing.MileageKm);
    }

    [Fact]
    public async Task SearchAsync_FiltersByEngineCcPriceAndCity()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, _) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        await service.CreateAsync(BikeForm(bikes.Id, price: 4000, cc: 125), seller.Id);
        await service.CreateAsync(BikeForm(bikes.Id, price: 9000, cc: 689), seller.Id);
        await service.CreateAsync(BikeForm(bikes.Id, price: 15000, cc: 1000), seller.Id);
        await service.CreateAsync(BikeForm(bikes.Id, price: 8000, cc: 650, city: "Пловдив"), seller.Id);

        var result = await service.SearchAsync(new ListingSearchModel
        {
            MinEngineCc = 500, MaxEngineCc = 1000, MaxPrice = 10000, City = "софия",
        }, 20);

        var listing = Assert.Single(result.Items);
        Assert.Equal(689, listing.EngineCc);
    }

    [Fact]
    public async Task SearchAsync_TextQuery_MatchesTitleAndMake_CaseInsensitive()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, parts) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        await service.CreateAsync(BikeForm(bikes.Id), seller.Id);
        var helmet = BikeForm(parts.Id);
        helmet.Title = "Каска Shoei";
        await service.CreateAsync(helmet, seller.Id);

        var result = await service.SearchAsync(new ListingSearchModel { Query = "YAMAHA" }, 20);

        Assert.Equal("Yamaha MT-07 689", Assert.Single(result.Items).Title);
    }

    [Theory]
    [InlineData(ListingSort.PriceAscending, new[] { 4000, 9000, 15000 })]
    [InlineData(ListingSort.PriceDescending, new[] { 15000, 9000, 4000 })]
    public async Task SearchAsync_SortsByPrice(ListingSort sort, int[] expected)
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, _) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        foreach (var price in new[] { 9000, 15000, 4000 })
        {
            await service.CreateAsync(BikeForm(bikes.Id, price: price), seller.Id);
        }

        var result = await service.SearchAsync(new ListingSearchModel { Sort = sort }, 20);

        Assert.Equal(expected.Select(p => (decimal)p), result.Items.Select(l => l.Price));
    }

    [Fact]
    public async Task SearchAsync_SoldAndDeletedListings_AreHidden()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, _) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        var sold = await service.CreateAsync(BikeForm(bikes.Id), seller.Id);
        var deleted = await service.CreateAsync(BikeForm(bikes.Id), seller.Id);
        var reserved = await service.CreateAsync(BikeForm(bikes.Id), seller.Id);
        await service.ChangeStatusAsync(sold, ListingStatus.Sold, seller.Id);
        await service.DeleteAsync(deleted, seller.Id, canModerate: false);
        await service.ChangeStatusAsync(reserved, ListingStatus.Reserved, seller.Id);

        var result = await service.SearchAsync(new ListingSearchModel(), 20);

        Assert.Equal(reserved, Assert.Single(result.Items).Id);
        Assert.Equal(2, (await service.GetBySellerAsync(seller.Id)).Count); // sold is still in "my listings"
    }

    [Fact]
    public async Task UpdateAsync_RemovesSelectedImage_AndMovesCover()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, _) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        var form = BikeForm(bikes.Id);
        form.Images = [TestFiles.Create("a.jpg"), TestFiles.Create("b.jpg")];
        var id = await service.CreateAsync(form, seller.Id);

        var edit = (await service.GetForEditAsync(id, seller.Id))!;
        var cover = edit.ExistingImages.Single(i => i.IsCover);
        edit.RemoveImageIds = [cover.Id];
        edit.Price = 8500;
        Assert.True(await service.UpdateAsync(id, edit, seller.Id));

        var details = (await service.GetDetailsAsync(id))!;
        Assert.Equal(8500, details.Price);
        Assert.Equal("/uploads/listings/b.jpg", Assert.Single(details.Images).Url);
        Assert.Equal("/uploads/listings/b.jpg", details.CoverImageUrl);
        this.fileStorage.Verify(s => s.DeleteAsync("/uploads/listings/a.jpg", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAndStatus_ByAnotherUser_AreRejected()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db, "seller");
        var other = await TestDb.AddUserAsync(db, "other");
        var (bikes, _) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        var id = await service.CreateAsync(BikeForm(bikes.Id), seller.Id);

        Assert.Null(await service.GetForEditAsync(id, other.Id));
        Assert.False(await service.UpdateAsync(id, BikeForm(bikes.Id, price: 1), other.Id));
        Assert.False(await service.ChangeStatusAsync(id, ListingStatus.Sold, other.Id));
        Assert.False(await service.DeleteAsync(id, other.Id, canModerate: false));
        Assert.True(await service.DeleteAsync(id, other.Id, canModerate: true));
    }

    [Fact]
    public async Task GetDetailsAsync_ShowsSellerAverageRating()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db, "seller");
        var buyer1 = await TestDb.AddUserAsync(db, "buyer1");
        var buyer2 = await TestDb.AddUserAsync(db, "buyer2");
        var (bikes, _) = await AddCategoriesAsync(db);
        var id = await this.Service(db).CreateAsync(BikeForm(bikes.Id), seller.Id);
        db.Reviews.AddRange(
            new Review { SellerId = seller.Id, ReviewerId = buyer1.Id, Rating = 5 },
            new Review { SellerId = seller.Id, ReviewerId = buyer2.Id, Rating = 4 });
        await db.SaveChangesAsync();

        var details = (await this.Service(db).GetDetailsAsync(id))!;

        Assert.Equal(4.5, details.SellerRating);
        Assert.Equal(2, details.SellerReviewsCount);
    }

    [Fact]
    public async Task IncrementViewsAsync_IncreasesCounter()
    {
        await using var db = TestDb.Create();
        var seller = await TestDb.AddUserAsync(db);
        var (bikes, _) = await AddCategoriesAsync(db);
        var service = this.Service(db);
        var id = await service.CreateAsync(BikeForm(bikes.Id), seller.Id);

        await service.IncrementViewsAsync(id);
        await service.IncrementViewsAsync(id);

        Assert.Equal(2, (await service.GetDetailsAsync(id))!.ViewsCount);
    }

    [Fact]
    public void ValidateVehicleSpecs_MissingFields_ReturnsErrorForEach()
    {
        var form = new ListingFormModel { CategoryId = 1, Title = "Мотор", Description = "..." };

        var errors = form.ValidateVehicleSpecs().SelectMany(e => e.MemberNames).ToList();

        Assert.Equal(["Make", "Model", "Year", "MileageKm", "EngineCc", "MotorcycleCategory"], errors);
    }

    [Fact]
    public void Validate_TooManyImages_ReturnsError()
    {
        var form = BikeForm(1);
        form.Images = Enumerable.Range(0, 11).Select(i => TestFiles.Create($"{i}.jpg")).ToList();

        Assert.Contains(form.Validate(new(form)), e => e.MemberNames.Contains("Images"));
    }
}

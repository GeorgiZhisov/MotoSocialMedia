using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MotoGrid.Data;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Common;
using MotoGrid.Services.Listings.Models;
using MotoGrid.Services.Storage;

namespace MotoGrid.Services.Listings;

public class ListingService : IListingService
{
    private const string ImagesFolder = "listings";

    private readonly ApplicationDbContext db;
    private readonly IFileStorage fileStorage;

    public ListingService(ApplicationDbContext db, IFileStorage fileStorage)
    {
        this.db = db;
        this.fileStorage = fileStorage;
    }

    public async Task<PagedList<ListingCardViewModel>> SearchAsync(ListingSearchModel search, int pageSize)
    {
        var query = this.VisibleListings()
            .Where(l => l.Status == ListingStatus.Active || l.Status == ListingStatus.Reserved);

        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var text = search.Query.Trim().ToLower();
            query = query.Where(l =>
                l.Title.ToLower().Contains(text) ||
                l.Description.ToLower().Contains(text) ||
                (l.Make != null && l.Make.ToLower().Contains(text)) ||
                (l.Model != null && l.Model.ToLower().Contains(text)));
        }

        if (search.CategoryId is int categoryId)
        {
            query = query.Where(l => l.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(search.City))
        {
            var city = search.City.Trim().ToLower();
            query = query.Where(l => l.City.ToLower() == city);
        }

        if (search.Condition is ListingCondition condition)
        {
            query = query.Where(l => l.Condition == condition);
        }

        if (search.MotorcycleCategory is MotorcycleCategory motorcycleCategory)
        {
            query = query.Where(l => l.MotorcycleCategory == motorcycleCategory);
        }

        if (search.MinPrice is decimal minPrice)
        {
            query = query.Where(l => l.Price >= minPrice);
        }

        if (search.MaxPrice is decimal maxPrice)
        {
            query = query.Where(l => l.Price <= maxPrice);
        }

        if (search.MinEngineCc is int minCc)
        {
            query = query.Where(l => l.EngineCc >= minCc);
        }

        if (search.MaxEngineCc is int maxCc)
        {
            query = query.Where(l => l.EngineCc <= maxCc);
        }

        if (search.MinYear is int minYear)
        {
            query = query.Where(l => l.Year >= minYear);
        }

        if (search.MaxYear is int maxYear)
        {
            query = query.Where(l => l.Year <= maxYear);
        }

        if (search.MaxMileageKm is int maxMileage)
        {
            query = query.Where(l => l.MileageKm <= maxMileage);
        }

        query = search.Sort switch
        {
            ListingSort.PriceAscending => query.OrderBy(l => l.Price).ThenByDescending(l => l.Id),
            ListingSort.PriceDescending => query.OrderByDescending(l => l.Price).ThenByDescending(l => l.Id),
            ListingSort.YearDescending => query.OrderByDescending(l => l.Year).ThenByDescending(l => l.Id),
            ListingSort.MileageAscending => query.OrderBy(l => l.MileageKm == null).ThenBy(l => l.MileageKm).ThenByDescending(l => l.Id),
            _ => query.OrderByDescending(l => l.CreatedOn).ThenByDescending(l => l.Id),
        };

        var page = PagedList<ListingCardViewModel>.NormalizePage(search.Page);
        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToCard())
            .ToListAsync();

        return new PagedList<ListingCardViewModel>(items, page, pageSize, total);
    }

    public async Task<ListingDetailsViewModel?> GetDetailsAsync(int id) =>
        await this.VisibleListings()
            .Where(l => l.Id == id)
            .Select(l => new ListingDetailsViewModel
            {
                Id = l.Id,
                Title = l.Title,
                Price = l.Price,
                City = l.City,
                Condition = l.Condition,
                Status = l.Status,
                CategoryName = l.Category.Name,
                Year = l.Year,
                MileageKm = l.MileageKm,
                EngineCc = l.EngineCc,
                CreatedOn = l.CreatedOn,
                Description = l.Description,
                IsVehicle = l.Category.IsVehicle,
                Make = l.Make,
                Model = l.Model,
                MotorcycleCategory = l.MotorcycleCategory,
                Modifications = l.Modifications,
                ViewsCount = l.ViewsCount,
                Images = l.Images
                    .Where(i => !i.IsDeleted)
                    .OrderByDescending(i => i.IsCover)
                    .ThenBy(i => i.Id)
                    .Select(i => new ListingImageViewModel { Id = i.Id, Url = i.Url, IsCover = i.IsCover })
                    .ToList(),
                CoverImageUrl = l.Images.Where(i => !i.IsDeleted && i.IsCover).Select(i => i.Url).FirstOrDefault(),
                SellerId = l.SellerId,
                SellerName = l.Seller.DisplayName,
                SellerAvatarUrl = l.Seller.AvatarUrl,
                SellerCity = l.Seller.City,
                SellerMemberSince = l.Seller.CreatedOn,
                SellerRating = l.Seller.ReceivedReviews.Where(r => !r.IsDeleted).Average(r => (double?)r.Rating),
                SellerReviewsCount = l.Seller.ReceivedReviews.Count(r => !r.IsDeleted),
            })
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<ListingCardViewModel>> GetBySellerAsync(string sellerId) =>
        await this.VisibleListings()
            .Where(l => l.SellerId == sellerId)
            .OrderByDescending(l => l.CreatedOn)
            .Select(ToCard())
            .ToListAsync();

    public async Task<IReadOnlyList<ListingCategoryViewModel>> GetCategoriesAsync() =>
        await this.db.ListingCategories
            .AsNoTracking()
            .Where(c => !c.IsDeleted)
            .OrderByDescending(c => c.IsVehicle)
            .ThenBy(c => c.Name)
            .Select(c => new ListingCategoryViewModel { Id = c.Id, Name = c.Name, IsVehicle = c.IsVehicle })
            .ToListAsync();

    public async Task<bool?> IsVehicleCategoryAsync(int categoryId) =>
        await this.db.ListingCategories
            .Where(c => c.Id == categoryId && !c.IsDeleted)
            .Select(c => (bool?)c.IsVehicle)
            .FirstOrDefaultAsync();

    public async Task<ListingFormModel?> GetForEditAsync(int id, string sellerId) =>
        await this.VisibleListings()
            .Where(l => l.Id == id && l.SellerId == sellerId)
            .Select(l => new ListingFormModel
            {
                CategoryId = l.CategoryId,
                Title = l.Title,
                Description = l.Description,
                Price = l.Price,
                Condition = l.Condition,
                City = l.City,
                Make = l.Make,
                Model = l.Model,
                Year = l.Year,
                MileageKm = l.MileageKm,
                EngineCc = l.EngineCc,
                MotorcycleCategory = l.MotorcycleCategory,
                Modifications = l.Modifications,
                ExistingImages = l.Images
                    .Where(i => !i.IsDeleted)
                    .OrderByDescending(i => i.IsCover)
                    .ThenBy(i => i.Id)
                    .Select(i => new ListingImageViewModel { Id = i.Id, Url = i.Url, IsCover = i.IsCover })
                    .ToList(),
            })
            .FirstOrDefaultAsync();

    public async Task<int> CreateAsync(ListingFormModel model, string sellerId)
    {
        var isVehicle = await this.IsVehicleCategoryAsync(model.CategoryId)
            ?? throw new InvalidOperationException("The category does not exist.");

        var listing = new Listing { SellerId = sellerId };
        Map(model, listing, isVehicle);
        await this.AddImagesAsync(listing, model.Images);
        EnsureCover(listing);

        this.db.Listings.Add(listing);
        await this.db.SaveChangesAsync();
        return listing.Id;
    }

    public async Task<bool> UpdateAsync(int id, ListingFormModel model, string sellerId)
    {
        var listing = await this.db.Listings
            .Include(l => l.Images.Where(i => !i.IsDeleted))
            .FirstOrDefaultAsync(l => l.Id == id && l.SellerId == sellerId && !l.IsDeleted);

        var isVehicle = await this.IsVehicleCategoryAsync(model.CategoryId);
        if (listing is null || isVehicle is null)
        {
            return false;
        }

        Map(model, listing, isVehicle.Value);

        foreach (var image in listing.Images.Where(i => model.RemoveImageIds.Contains(i.Id)).ToList())
        {
            image.IsDeleted = true;
            image.DeletedOn = DateTime.UtcNow;
            image.IsCover = false;
            await this.fileStorage.DeleteAsync(image.Url);
        }

        await this.AddImagesAsync(listing, model.Images);
        EnsureCover(listing);

        await this.db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ChangeStatusAsync(int id, ListingStatus status, string sellerId)
    {
        if (!Enum.IsDefined(status))
        {
            return false;
        }

        var listing = await this.db.Listings.FirstOrDefaultAsync(l => l.Id == id && l.SellerId == sellerId && !l.IsDeleted);
        if (listing is null)
        {
            return false;
        }

        listing.Status = status;
        await this.db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id, string userId, bool canModerate)
    {
        var listing = await this.db.Listings.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);
        if (listing is null || (listing.SellerId != userId && !canModerate))
        {
            return false;
        }

        listing.IsDeleted = true;
        listing.DeletedOn = DateTime.UtcNow;
        await this.db.SaveChangesAsync();
        return true;
    }

    public async Task IncrementViewsAsync(int id)
    {
        var listing = await this.db.Listings.FindAsync(id);
        if (listing is not null)
        {
            listing.ViewsCount++;
            await this.db.SaveChangesAsync();
        }
    }

    private static Expression<Func<Listing, ListingCardViewModel>> ToCard() =>
        l => new ListingCardViewModel
        {
            Id = l.Id,
            Title = l.Title,
            Price = l.Price,
            City = l.City,
            Condition = l.Condition,
            Status = l.Status,
            CategoryName = l.Category.Name,
            Year = l.Year,
            MileageKm = l.MileageKm,
            EngineCc = l.EngineCc,
            CoverImageUrl = l.Images.Where(i => !i.IsDeleted && i.IsCover).Select(i => i.Url).FirstOrDefault(),
            CreatedOn = l.CreatedOn,
        };

    private static void Map(ListingFormModel model, Listing listing, bool isVehicle)
    {
        listing.CategoryId = model.CategoryId;
        listing.Title = model.Title.Trim();
        listing.Description = model.Description.Trim();
        listing.Price = model.Price ?? throw new ArgumentException("The price is required.", nameof(model));
        listing.Condition = model.Condition;
        listing.City = model.City.Trim();

        // Vehicle specifications are kept only for the "Motorcycles" category
        listing.Make = isVehicle ? model.Make?.Trim() : null;
        listing.Model = isVehicle ? model.Model?.Trim() : null;
        listing.Year = isVehicle ? model.Year : null;
        listing.MileageKm = isVehicle ? model.MileageKm : null;
        listing.EngineCc = isVehicle ? model.EngineCc : null;
        listing.MotorcycleCategory = isVehicle ? model.MotorcycleCategory : null;
        listing.Modifications = isVehicle && !string.IsNullOrWhiteSpace(model.Modifications) ? model.Modifications.Trim() : null;
    }

    /// <summary>The first image becomes the cover if there is no cover yet.</summary>
    private static void EnsureCover(Listing listing)
    {
        var active = listing.Images.Where(i => !i.IsDeleted).ToList();
        if (active.Count > 0 && !active.Any(i => i.IsCover))
        {
            active[0].IsCover = true;
        }
    }

    private async Task AddImagesAsync(Listing listing, IEnumerable<Microsoft.AspNetCore.Http.IFormFile> files)
    {
        var activeCount = listing.Images.Count(i => !i.IsDeleted);
        foreach (var file in files.Take(ListingFormModel.MaxImages - activeCount))
        {
            await using var stream = file.OpenReadStream();
            var url = await this.fileStorage.SaveAsync(stream, file.FileName, ImagesFolder);
            listing.Images.Add(new ListingImage { Url = url });
        }
    }

    private IQueryable<Listing> VisibleListings() =>
        this.db.Listings.AsNoTracking().Where(l => !l.IsDeleted && !l.Seller.IsDeleted);
}

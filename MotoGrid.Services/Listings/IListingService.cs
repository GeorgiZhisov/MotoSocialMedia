using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Common;
using MotoGrid.Services.Listings.Models;

namespace MotoGrid.Services.Listings;

/// <summary>
/// Business logic for the marketplace.
/// </summary>
public interface IListingService
{
    /// <summary>Active and reserved listings that match the filters.</summary>
    Task<PagedList<ListingCardViewModel>> SearchAsync(ListingSearchModel search, int pageSize);

    Task<ListingDetailsViewModel?> GetDetailsAsync(int id);

    /// <summary>All listings of a seller, including sold and archived ones.</summary>
    Task<IReadOnlyList<ListingCardViewModel>> GetBySellerAsync(string sellerId);

    Task<IReadOnlyList<ListingCategoryViewModel>> GetCategoriesAsync();

    /// <returns>True for the "Motorcycles" category, false for others, null if the category does not exist.</returns>
    Task<bool?> IsVehicleCategoryAsync(int categoryId);

    Task<ListingFormModel?> GetForEditAsync(int id, string sellerId);

    Task<int> CreateAsync(ListingFormModel model, string sellerId);

    Task<bool> UpdateAsync(int id, ListingFormModel model, string sellerId);

    Task<bool> ChangeStatusAsync(int id, ListingStatus status, string sellerId);

    Task<bool> DeleteAsync(int id, string userId, bool canModerate);

    Task IncrementViewsAsync(int id);
}

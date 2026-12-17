using MotoGrid.Data.Models.Enums;

namespace MotoGrid.Services.Listings.Models;

/// <summary>A listing in the search results.</summary>
public class ListingCardViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public decimal Price { get; set; }

    public string City { get; set; } = null!;

    public ListingCondition Condition { get; set; }

    public ListingStatus Status { get; set; }

    public string CategoryName { get; set; } = null!;

    public int? Year { get; set; }

    public int? MileageKm { get; set; }

    public int? EngineCc { get; set; }

    public string? CoverImageUrl { get; set; }

    public DateTime CreatedOn { get; set; }
}

public class ListingDetailsViewModel : ListingCardViewModel
{
    public string Description { get; set; } = null!;

    public bool IsVehicle { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public MotorcycleCategory? MotorcycleCategory { get; set; }

    public string? Modifications { get; set; }

    public int ViewsCount { get; set; }

    public IReadOnlyList<ListingImageViewModel> Images { get; set; } = [];

    public string SellerId { get; set; } = null!;

    public string SellerName { get; set; } = null!;

    public string? SellerAvatarUrl { get; set; }

    public string? SellerCity { get; set; }

    public DateTime SellerMemberSince { get; set; }

    /// <summary>Average rating of the seller (1-5), null if nobody has rated them yet.</summary>
    public double? SellerRating { get; set; }

    public int SellerReviewsCount { get; set; }
}

public class ListingImageViewModel
{
    public int Id { get; set; }

    public string Url { get; set; } = null!;

    public bool IsCover { get; set; }
}

public class ListingCategoryViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public bool IsVehicle { get; set; }
}

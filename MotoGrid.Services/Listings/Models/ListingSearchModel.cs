using System.ComponentModel.DataAnnotations;
using MotoGrid.Data.Models.Enums;

namespace MotoGrid.Services.Listings.Models;

public enum ListingSort
{
    [Display(Name = "Най-нови")]
    Newest = 1,
    [Display(Name = "Цена – възходящо")]
    PriceAscending,
    [Display(Name = "Цена – низходящо")]
    PriceDescending,
    [Display(Name = "Година – най-нови")]
    YearDescending,
    [Display(Name = "Пробег – най-малък")]
    MileageAscending,
}

/// <summary>
/// Search text and filters from the marketplace page (bound from the query string).
/// </summary>
public class ListingSearchModel
{
    public string? Query { get; set; }

    public int? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public int? MinEngineCc { get; set; }

    public int? MaxEngineCc { get; set; }

    public int? MinYear { get; set; }

    public int? MaxYear { get; set; }

    public int? MaxMileageKm { get; set; }

    public string? City { get; set; }

    public ListingCondition? Condition { get; set; }

    public MotorcycleCategory? MotorcycleCategory { get; set; }

    public ListingSort Sort { get; set; } = ListingSort.Newest;

    public int Page { get; set; } = 1;
}

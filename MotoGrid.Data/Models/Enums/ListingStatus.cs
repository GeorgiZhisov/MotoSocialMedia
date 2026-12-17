using System.ComponentModel.DataAnnotations;

namespace MotoGrid.Data.Models.Enums;

public enum ListingStatus
{
    [Display(Name = "Активна")]
    Active = 1,
    [Display(Name = "Резервирана")]
    Reserved,
    [Display(Name = "Продадена")]
    Sold,
    [Display(Name = "Архивирана")]
    Archived,
}

using System.ComponentModel.DataAnnotations;

namespace MotoGrid.Data.Models.Enums;

public enum ListingCondition
{
    [Display(Name = "Нов")]
    New = 1,
    [Display(Name = "Употребяван")]
    Used,
    [Display(Name = "За части")]
    ForParts,
}

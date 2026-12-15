using System.ComponentModel.DataAnnotations;

namespace MotoGrid.Data.Models.Enums;

public enum MotorcycleCategory
{
    [Display(Name = "Нейкид")]
    Naked = 1,
    [Display(Name = "Спортен")]
    Sport,
    [Display(Name = "Спорт-туринг")]
    SportTouring,
    [Display(Name = "Туринг")]
    Touring,
    [Display(Name = "Адвенчър")]
    Adventure,
    [Display(Name = "Круизър")]
    Cruiser,
    [Display(Name = "Чопър")]
    Chopper,
    [Display(Name = "Ендуро")]
    Enduro,
    [Display(Name = "Мотокрос")]
    Motocross,
    [Display(Name = "Супермото")]
    Supermoto,
    [Display(Name = "Скутер")]
    Scooter,
    [Display(Name = "Класически")]
    Classic,
    [Display(Name = "Къстъм")]
    Custom,
    [Display(Name = "Друг")]
    Other,
}

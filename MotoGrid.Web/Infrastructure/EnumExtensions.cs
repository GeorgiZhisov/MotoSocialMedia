using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace MotoGrid.Web.Infrastructure;

public static class EnumExtensions
{
    /// <summary>Returns the [Display(Name = ...)] text of an enum value, e.g. "Нейкид".</summary>
    public static string GetDisplayName(this Enum value) =>
        value.GetType()
            .GetMember(value.ToString())
            .FirstOrDefault()?
            .GetCustomAttribute<DisplayAttribute>()?
            .GetName()
        ?? value.ToString();
}

using System.Globalization;

namespace MotoGrid.Web.Infrastructure;

public static class FormatExtensions
{
    private static readonly CultureInfo Bulgarian = new("bg-BG");

    /// <summary>Price in euro, e.g. "9 500 €" (Bulgaria uses the euro since 2026).</summary>
    public static string ToPrice(this decimal price) =>
        price % 1 == 0
            ? price.ToString("N0", Bulgarian) + " €"
            : price.ToString("N2", Bulgarian) + " €";

    /// <summary>A number with a thousands separator, e.g. "20 000".</summary>
    public static string ToGrouped(this int value) => value.ToString("N0", Bulgarian);
}

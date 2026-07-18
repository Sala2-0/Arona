using System.Globalization;

namespace Global.Extensions;

public static class DateOnlyExtensions
{
    public static string ToInvariantCultureDateString(this DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
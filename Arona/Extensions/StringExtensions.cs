using Global.Enums;

namespace Arona.Extensions;

public static class StringExtensions
{
    /// <summary>
    /// Adds backslash infront of every underscore to disable discord's Markdown and correctly display clan name/tag
    /// </summary>
    public static string? DisableMarkdown(this string? value) =>
        string.IsNullOrEmpty(value) ? null : value.Replace("_", "\\_");

    public static int ParseHex(this string hexString)
    {
        var hexInput = hexString.TrimStart('#');
        var colorInt = int.Parse(hexInput, System.Globalization.NumberStyles.HexNumber);
        
        return colorInt;
    }

    public static Region RealmToRegion(this string realm) => realm.ToLower() switch
    {
        "eu" => Region.Europe,
        "us" => Region.NorthAmerica,
        "sg" => Region.Asia,
        _    => throw new ArgumentException($"'{realm}' is not a valid API realm mapping.", nameof(realm))
    };
    
    public static Region DomainToRegion(this string domain) => domain.ToLower() switch
    {
        "eu"    => Region.Europe,
        "com"   => Region.NorthAmerica,
        "asia"  => Region.Asia,
        _       => throw new ArgumentException($"'{domain}' is not a valid domain mapping.", nameof(domain))
    };
    
    public static Region RegionStringToEnum(this string region) => region.ToLower() switch
    {
        "eu"    => Region.Europe,
        "asia"  => Region.Asia,
        "na"    => Region.NorthAmerica,
        _       => throw new ArgumentException($"Invalid region string '{region}'", nameof(region))
    };
    
    public static string GetPlural(string singular, string plural, int count) => count == 1 ? singular : plural;
}
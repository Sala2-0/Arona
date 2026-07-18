using Global.Enums;

namespace Global.Extensions;

public static class RegionExtensions
{
    /// <summary>
    /// Maps Region to the "Domain" API requirements ("eu", "com", "asia")
    /// </summary>
    /// <param name="region"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public static string ToDomain(this Region region) => region switch
    {
        Region.Europe       => "eu",
        Region.NorthAmerica => "com",
        Region.Asia         => "asia",
        _                   => throw new ArgumentOutOfRangeException(nameof(region))
    };
    
    /// <summary>
    /// Maps Region to the "Realm" API requirements ("eu", "us", "sg")
    /// </summary>
    /// <param name="region"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public static string ToRealm(this Region region) => region switch
    {
        Region.Europe       => "eu",
        Region.NorthAmerica => "us",
        Region.Asia         => "sg",
        _                   => throw new ArgumentOutOfRangeException(nameof(region))
    };
    
    public static string ToRealm(this Region? region) => region switch
    {
        Region.Europe       => "eu",
        Region.NorthAmerica => "us",
        Region.Asia         => "sg",
        _                   => throw new ArgumentOutOfRangeException(nameof(region))
    };
    
    public static string ToRegionString(this Region region) => region switch
    {
        Region.Europe       => "EU",
        Region.NorthAmerica => "NA",
        Region.Asia         => "ASIA",
        _                   => throw new ArgumentOutOfRangeException(nameof(region))
    };
}
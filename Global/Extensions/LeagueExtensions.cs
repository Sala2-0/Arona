using Global.Enums;

namespace Global.Extensions;

public static class LeagueExtensions
{
    public static double GetExponent(this League league) => league switch
    {
        League.Hurricane => 1.0,    // Hurricane
        League.Typhoon => 0.8,      // Typhoon
        League.Storm => 0.6,        // Storm
        League.Gale => 0.4,         // Gale
        League.Squall => 0.2,       // Squall
        _ => 0                      // Undefined
    };
    
    /// <summary>
    /// Gets the color of a clan's league.
    /// </summary>
    /// <param name="league">
    /// League enum value.
    /// </param>
    /// <returns></returns>
    public static int GetColor(this League league) => league switch
    {
        League.Hurricane => 0xcda4ff,   // Hurricane
        League.Typhoon => 0xbee7bd,     // Typhoon
        League.Storm => 0xe3d6a0,       // Storm
        League.Gale => 0xcce4e4,        // Gale
        League.Squall => 0xcc9966,      // Squall
        _ => 0xffffff                   // Undefined
    };
}
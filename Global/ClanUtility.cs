using Global.Models.Api.ClansDomain;
using Global.Enums;

namespace Global;

public static class ClanUtility
{
    public static double CalculateWinRate(int battlesCount, int winsCount) => battlesCount is 0 || winsCount is 0
        ? 0
        : Math.Floor((double)battlesCount / winsCount * 100) / 100;
    
    public static double CalculateSuccessFactor(int publicRating, int battlesCount, double leagueExponent)
    {
        if (battlesCount == 0) return 0.0;
        
        // Subtrahera 1000 för att ta bort överskott med rating som läggs till i public rating
        var normalizedRating = publicRating - 1000;
        var battles = Math.Max(battlesCount, 1);

        return Math.Round(Math.Pow(normalizedRating, leagueExponent) / 15 * ((double)normalizedRating / battles) / 10, 2);
    }

    public static Rating GetDefaultRating(Team team, int seasonNumber) => new()
    {
        Team = team,
        League = League.Squall,
        Division = Division.Group2,
        BattlesCount = 0,
        DivisionRating = 0,
        WinsCount = 0,
        PublicRating = 1100,
        SeasonNumber = seasonNumber,
        Stage = null
    };
}
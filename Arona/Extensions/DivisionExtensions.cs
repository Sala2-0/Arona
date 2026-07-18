using Global.Enums;

namespace Arona.Extensions;

public static class DivisionExtensions
{
    public static string ToRomanNumeral(this Division division) => division switch
    {
        Division.Group1 => "I",
        Division.Group2 => "II",
        Division.Group3 => "III",
        _ => throw new ArgumentOutOfRangeException(nameof(division), division, "Unknown value")
    };
}
namespace Arona.Extensions;

public static class DoubleExtensions
{
    public static string ToPercentageString(this double value) => $"{Math.Round(value * 100, digits: 2)}%";
}
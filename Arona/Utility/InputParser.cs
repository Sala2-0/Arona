using Arona.Extensions;
using Global.Extensions;

namespace Arona.Utility;

public static class InputParser
{
    public static (string Domain, string? Search) ParseInput(string input)
    {
        var domain = "eu";
        string? search = null;

        if (string.IsNullOrEmpty(input))
        {
            return (domain, search);
        }
        
        var split = input.Split(' ', 2);
        if (split.Length is 2)
        {
            if (split[1].Length > 2)
            {
                search = split[1];
            }
            
            try
            {
                domain = split[0].RegionStringToEnum().ToDomain();
            }
            catch (Exception e) 
            {
                Console.WriteLine(e);
            }
        }
        else if (split[0].Length > 2)
        {
            search = split[0];
        }
        
        return (domain, search);
    }
}
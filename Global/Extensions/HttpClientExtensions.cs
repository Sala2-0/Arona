using System.Text.Json;

namespace Global.Extensions;

public static class HttpClientExtensions
{
    public static async Task<T> GetAndParseAsync<T>(this HttpClient httpClient, string url) where T : class
    {
        var response = await httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();
            
        var stringData = await response.Content.ReadAsStringAsync();
        var data = JsonSerializer.Deserialize<T>(stringData);
        
        return data ?? throw new JsonException("Response data is null");
    }
}
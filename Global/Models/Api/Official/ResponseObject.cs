using System.Text.Json.Serialization;

namespace Models.Api.Official;

/// <summary>
/// Used to deserialize responses from Official API and only extract what we need.
/// </summary>
/// <remarks>This version is for data that deserializes to an object</remarks>
/// <typeparam name="T">
/// Property that [JsonPropertyName("data")] deserializes to.
/// </typeparam>
public record ResponseObject<T>
{
    [JsonPropertyName("data")]
    public required IReadOnlyDictionary<string, T> Data { get; init; }
}
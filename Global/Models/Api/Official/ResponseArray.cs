using System.Text.Json.Serialization;

namespace Models.Api.Official;

/// <summary>
/// Used to deserialize responses from Official API and only extract what we need.
/// </summary>
/// <remarks>This version is for data that deserializes to an array</remarks>
/// <typeparam name="T">
/// Property that [JsonPropertyName("data")] deserializes to.
/// </typeparam>
public record ResponseArray<T>
{
    [JsonPropertyName("data")]
    public required IReadOnlyCollection<T> Data { get; init; }
}
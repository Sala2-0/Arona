using System.Text.Json.Serialization;

namespace Global.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StageType
{
    [JsonStringEnumMemberName("promotion")]
    Promotion,

    [JsonStringEnumMemberName("demotion")]
    Demotion,
}
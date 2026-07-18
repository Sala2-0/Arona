using System.Text.Json.Serialization;

namespace Global.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Rank
{
    [JsonStringEnumMemberName("commander")]
    Commander,

    [JsonStringEnumMemberName("executive_officer")]
    DeputyCommander,

    [JsonStringEnumMemberName("recruitment_officer")]
    Recruiter,

    [JsonStringEnumMemberName("commissioned_officer")]
    CommissionedOfficer,

    [JsonStringEnumMemberName("officer")]
    LineOfficer,

    [JsonStringEnumMemberName("private")]
    Midshipman,
}
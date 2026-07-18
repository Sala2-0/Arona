using Arona.Extensions.NetCord;
using Arona.Services;
using Global.Interfaces;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Leaderboard;

[GlobalSlashCommand("leaderboard", "Collection of commands regarding clan battle leaderboard")]
public partial class LeaderboardCommands(
    HttpClient httpClient,
    EmbedCreator embedCreator,
    IUserRepository userRepo
) : ApplicationCommandModule<ApplicationCommandContext>;
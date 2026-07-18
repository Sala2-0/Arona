using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Leaderboard;

public partial class LeaderboardCommands
{
    [SubSlashCommand("clear", "Clears the current leaderboard")]
    public string Clear()
    {
        var user = userRepo.GetUser(Context.Interaction.User.Id);
        user.UserClanLeaderboard.Clear();

        userRepo.Upsert(user);
        return "I cleared your leaderboard ^^";
    }
}
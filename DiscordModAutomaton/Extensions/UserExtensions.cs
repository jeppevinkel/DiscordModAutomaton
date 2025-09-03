using NetCord;

namespace DiscordModAutomaton.Extensions;

public static class UserExtensions
{
    public static string GetDisplayName(this User user)
    {
        return user switch
        {
            GuildUser guildUser => guildUser.Nickname ?? guildUser.GlobalName ?? guildUser.Username,
            _ => user.GlobalName ?? user.Username
        };
    }
}
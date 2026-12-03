#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.IO;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("resetplayer")]
    [CommandDescription("Reset all data for a player.")]
    [CommandSyntax("<player | steamid>")]
    [RegisterCommandPermission("uessentials.resetplayer")]
    public class CommandResetPlayer : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandResetPlayer(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.resetplayer");

            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            string arg = Context.Parameters[0];
            ulong steamId;
            UnturnedUser? targetUser = m_UnturnedUserDirectory.FindUser(arg, UserSearchMode.FindByNameOrId) as UnturnedUser;

            if (targetUser != null)
            {
                steamId = targetUser.SteamId.m_SteamID;
                await UniTask.SwitchToMainThread();
                Provider.kick(targetUser.SteamId, m_StringLocalizer["PLAYER_RESET_KICK"]);
            }
            else if (ulong.TryParse(arg, out steamId))
            {
                // Just using the SteamID
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", arg]);
                return;
            }

            await UniTask.SwitchToMainThread();
            ResetPlayer(steamId);
            
            await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_RESET", steamId]);
        }

        private void ResetPlayer(ulong steamId)
        {
            // Unturned stores player data in Servers/<ServerID>/Players/<SteamID>_<CharID>
            for (byte i = 0; i < 5; i++)
            {
                string playerPath = Path.Combine(ReadWrite.PATH, ServerSavedata.directory.Substring(1), "Players", steamId.ToString() + "_" + i);
                
                if (Directory.Exists(playerPath))
                {
                    Directory.Delete(playerPath, true);
                }
            }
        }
    }
}

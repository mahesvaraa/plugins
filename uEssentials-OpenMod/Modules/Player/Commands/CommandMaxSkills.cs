#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Linq;
using UEssentialsOpenMod.Configuration;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("maxskills")]
    [CommandDescription("Sets all skills to max level for yourself or another player.")]
    [RegisterCommandPermission("uessentials.maxskills")]
    [RegisterCommandPermission("uessentials.maxskills.other")]
    [RegisterCommandPermission("uessentials.maxskills.all")]
    [RegisterCommandPermission("uessentials.maxskills.persistent")]
    public class CommandMaxSkills : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IGodVanishService m_GodVanishService;

        public CommandMaxSkills(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory,
            IGodVanishService godVanishService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_GodVanishService = godVanishService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser? targetUser = Context.Actor as UnturnedUser;
            bool overpower = false;

            if (Context.Parameters.Count == 0)
            {   
                if (targetUser == null)
                {   
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
                await CheckPermissionAsync("uessentials.maxskills");
            }
            else if (Context.Parameters.Count == 1)
            {   
                if (bool.TryParse(Context.Parameters[0], out overpower))
                {   
                    if (targetUser == null)
                    {   
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                        return;
                    }
                    await CheckPermissionAsync("uessentials.maxskills");
                    
                    m_GodVanishService.SetMaxSkillsOverpowered(targetUser.SteamId.m_SteamID.ToString(), overpower);
                }
                else
                {   
                    await CheckPermissionAsync("uessentials.maxskills.other");
                    var targetPlayerName = Context.Parameters[0];
                    targetUser = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                    if (targetUser == null)
                    {   
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                        return;
                    }
                }
            }
            else if (Context.Parameters.Count == 2)
            {   
                if (!bool.TryParse(Context.Parameters[0], out overpower))
                {   
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_BOOLEAN", Context.Parameters[0]]);
                    return;
                }
                
                string targetArg = Context.Parameters[1];
                if (targetArg.Equals("*", StringComparison.OrdinalIgnoreCase))
                {   
                    await CheckPermissionAsync("uessentials.maxskills.all");
                    var onlinePlayers = m_UnturnedUserDirectory.GetOnlineUsers().ToList();
                    await UniTask.SwitchToMainThread();
                    foreach (var player in onlinePlayers)
                    {   
                        if (player is UnturnedUser uUser)
                        {   
                            ApplyMaxSkills(uUser, overpower);
                            m_GodVanishService.SetMaxSkillsOverpowered(uUser.SteamId.m_SteamID.ToString(), overpower);
                            await player.PrintHintAsync(m_StringLocalizer["MAX_SKILLS"]);
                        }
                    }
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["MAX_SKILLS_ALL"]);
                    return;
                }
                else
                {   
                    await CheckPermissionAsync("uessentials.maxskills.other");
                    var targetPlayerName = targetArg;
                    targetUser = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                    if (targetUser == null)
                    {   
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                        return;
                    }

                    m_GodVanishService.SetMaxSkillsOverpowered(targetUser.SteamId.m_SteamID.ToString(), overpower);
                }
            }
            else
            {   
                throw new CommandWrongUsageException(Context);
            }

            if (targetUser != null)
            {   
                await UniTask.SwitchToMainThread();
                ApplyMaxSkills(targetUser, overpower);
                
                string statusMsg = overpower ? "MAX_SKILLS_PERSISTENT_ENABLED" : "MAX_SKILLS";
                
                if (targetUser == Context.Actor)
                {   
                    await Context.Actor.PrintHintAsync(m_StringLocalizer[statusMsg]);
                }
                else
                {   
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["MAX_SKILLS_TARGET", targetUser.DisplayName]);
                    await targetUser.PrintHintAsync(m_StringLocalizer[statusMsg]);
                }
            }
        }

        private void ApplyMaxSkills(UnturnedUser user, bool overpower)
        {   
            var player = user.Player.Player;
            if (overpower)
            {
                foreach (var skills in player.skills.skills)
                {
                    foreach (var skill in skills)
                    {
                        skill.maxUnlockableLevel = byte.MaxValue;
                        skill.max = byte.MaxValue;
                    }
                }
            }
            
            player.skills.ServerUnlockAllSkills();
        }
    }
}



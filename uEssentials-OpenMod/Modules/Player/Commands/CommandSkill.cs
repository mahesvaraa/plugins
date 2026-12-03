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
using System.Linq;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;
using System.Collections.Generic;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("skill")]
    [CommandDescription("Set the skill level of a player.")]
    [CommandSyntax("<skill> <value|max> OR <player|*> <skill> <value|max>")]
    [RegisterCommandPermission("uessentials.skill")]
    [RegisterCommandPermission("uessentials.skill.other")]
    [RegisterCommandPermission("uessentials.skill.all")]
    public class CommandSkill : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandSkill(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 2)
            {
                var user = Context.Actor as UnturnedUser;
                if (user == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.skill");
                await SetSkill(user, Context.Parameters[0], Context.Parameters[1]);
            }
            else if (Context.Parameters.Count == 3)
            {
                string targetArg = Context.Parameters[0];
                string skillName = Context.Parameters[1];
                string valueStr = Context.Parameters[2];

                if (targetArg == "*")
                {
                    await CheckPermissionAsync("uessentials.skill.all");
                    var onlinePlayers = m_UnturnedUserDirectory.GetOnlineUsers().ToList();
                    foreach (var player in onlinePlayers)
                    {
                        if (player is UnturnedUser uUser)
                        {
                            await SetSkill(uUser, skillName, valueStr, false);
                        }
                    }
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["SKILL_SET_ALL", skillName, valueStr]);
                }
                else
                {
                    await CheckPermissionAsync("uessentials.skill.other");
                    UnturnedUser? targetUser = m_UnturnedUserDirectory.FindUser(targetArg, UserSearchMode.FindByNameOrId) as UnturnedUser;
                    if (targetUser == null)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetArg]);
                        return;
                    }
                    await SetSkill(targetUser, skillName, valueStr);
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["SKILL_SET_PLAYER", skillName, targetUser.DisplayName, valueStr]);
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }
        }

        private async UniTask SetSkill(UnturnedUser user, string skillName, string valueStr, bool sendMessage = true)
        {
            await UniTask.SwitchToMainThread();
            var player = user.Player.Player;
            
            if (!TryGetSkill(skillName, out byte speciality, out byte skillIndex))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_SKILL", skillName]);
                return;
            }

            byte level;
            if (valueStr.Equals("max", StringComparison.OrdinalIgnoreCase))
            {
                level = player.skills.skills[speciality][skillIndex].max;
            }
            else if (byte.TryParse(valueStr, out level))
            {
                byte max = player.skills.skills[speciality][skillIndex].max;
                if (level > max) level = max;
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", valueStr]);
                return;
            }

            player.skills.ServerSetSkillLevel(speciality, skillIndex, level);

            if (sendMessage)
            {
                await user.PrintHintAsync(m_StringLocalizer["SKILL_SET", skillName, level]);
            }
        }

        private bool TryGetSkill(string name, out byte speciality, out byte index)
        {
            speciality = 0;
            index = 0;

            // Mapping skill names to speciality/index
            // Speciality 0: Offense
            // Speciality 1: Defense
            // Speciality 2: Support
            
            var skills = new Dictionary<string, (byte, byte)>(StringComparer.OrdinalIgnoreCase)
            {
                // Offense
                { "Overkill", (0, 0) },
                { "Sharpshooter", (0, 1) },
                { "Dexterity", (0, 2) },
                { "Cardio", (0, 3) },
                { "Exercise", (0, 4) },
                { "Diving", (0, 5) },
                { "Parkour", (0, 6) },
                
                // Defense
                { "Sneakybeaky", (1, 0) },
                { "Vitality", (1, 1) },
                { "Immunity", (1, 2) },
                { "Toughness", (1, 3) },
                { "Strength", (1, 4) },
                { "Warmblooded", (1, 5) },
                { "Survival", (1, 6) },
                
                // Support
                { "Healing", (2, 0) },
                { "Crafting", (2, 1) },
                { "Outdoors", (2, 2) },
                { "Cooking", (2, 3) },
                { "Mechanic", (2, 4) },
                { "Engineer", (2, 5) },
                { "Agriculture", (2, 6) }
            };

            if (skills.TryGetValue(name, out var result))
            {
                speciality = result.Item1;
                index = result.Item2;
                return true;
            }

            return false;
        }
    }
}

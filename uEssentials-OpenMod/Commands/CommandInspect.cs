using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;

using Cysharp.Threading.Tasks;

using OpenMod.Unturned.Users;
using OpenMod.API.Users;

namespace UEssentialsOpenMod.Commands
{
    [Command("inspect")]
    [CommandDescription("Shows information about the player")]
    public class CommandInspect : UnturnedCommand
    {
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandInspect(
            IUnturnedUserDirectory unturnedUserDirectory,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            var targetName = Context.Parameters[0];
            var targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId);

            if (targetUser == null || targetUser.Player == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:player_not_found", new { Name = targetName }]);
                return;
            }

            var target = targetUser.Player;
            var p = target.Player;
            await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:header", new { Name = targetUser.DisplayName }]);
            
            // Skills
            await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:skills_header"]);
            // Simple display of non-zero skills
            for (int i = 0; i < PlayerSkills.SPECIALITIES; i++)
            {
                for (int j = 0; j < p.skills.skills[i].Length; j++)
                {
                    var skill = p.skills.skills[i][j];
                    if (skill.level > 0)
                    {
                        await Context.Actor.PrintHintAsync($"- Skill [{i},{j}]: Level {skill.level}");
                    }
                }
            }

            // Health/Food/Water
            await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:stats", new { Health = p.life.health, Food = p.life.food, Water = p.life.water }]);

            // Top items (Primary, Secondary, Apparel)
            await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:equipped_header"]);
            if (p.equipment.asset != null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:holding", new { Item = p.equipment.asset.itemName }]);
            }
            
            var clothing = p.clothing;

            if (clothing.pants != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:pants", new { Id = clothing.pants }]);
            if (clothing.shirt != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:shirt", new { Id = clothing.shirt }]);
            if (clothing.backpack != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:backpack", new { Id = clothing.backpack }]);
            if (clothing.vest != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:vest", new { Id = clothing.vest }]);
            if (clothing.hat != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:hat", new { Id = clothing.hat }]);
            if (clothing.mask != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:mask", new { Id = clothing.mask }]);
            if (clothing.glasses != 0) await Context.Actor.PrintHintAsync(m_StringLocalizer["inspect:glasses", new { Id = clothing.glasses }]);
        }
    }
}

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
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("gotobed")]
    [CommandDescription("Teleports you to your bed.")]
    [RegisterCommandPermission("uessentials.gotobed")]
    [CommandAlias("bed")]
    public class CommandGoToBed : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandGoToBed(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;
            if (user == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.gotobed");

            await UniTask.SwitchToMainThread();

            var beds = GetBeds(user.SteamId.m_SteamID);

            if (beds.Count == 0)
            {
                await user.PrintHintAsync(m_StringLocalizer["GOTOBED_NOT_FOUND"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                if (beds.Count == 1)
                {
                    var (pos, rot) = beds[0];
                    user.Player.Player.teleportToLocationUnsafe(pos + Vector3.up * 1f, rot);
                    await user.PrintHintAsync(m_StringLocalizer["GOTOBED_SUCCESS"]);
                }
                else
                {
                    var bedList = string.Join(", ", beds.Select((_, i) => (i + 1).ToString()));
                    await user.PrintHintAsync(m_StringLocalizer["GOTOBED_MULTIPLE", bedList]);
                }
            }
            else if (Context.Parameters.Count == 1)
            {
                if (int.TryParse(Context.Parameters[0], out int index))
                {
                    index -= 1; // 1-based to 0-based
                    if (index >= 0 && index < beds.Count)
                    {
                        var (pos, rot) = beds[index];
                        user.Player.Player.teleportToLocationUnsafe(pos + Vector3.up * 1f, rot);
                        await user.PrintHintAsync(m_StringLocalizer["GOTOBED_SUCCESS"]);
                    }
                    else
                    {
                        await user.PrintHintAsync(m_StringLocalizer["GOTOBED_INVALID_INDEX"]);
                    }
                }
                else
                {
                    throw new CommandWrongUsageException(Context);
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }
        }

        private List<(Vector3, float)> GetBeds(ulong ownerId)
        {
            var beds = new List<(Vector3, float)>();
            
            // Search through all barricades for beds owned by the player
            for (byte x = 0; x < Regions.WORLD_SIZE; x++)
            {
                for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                {
                    var region = BarricadeManager.regions[x, y];
                    foreach (var drop in region.drops)
                    {
                        var interactable = drop.interactable as InteractableBed;
                        if (interactable != null && interactable.owner.m_SteamID == ownerId && interactable.isClaimed)
                        {
                            beds.Add((interactable.transform.position, interactable.transform.rotation.eulerAngles.y));
                        }
                    }
                }
            }
            
            return beds;
        }
    }
}

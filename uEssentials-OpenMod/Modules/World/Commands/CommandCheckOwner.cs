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
using UnityEngine;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("checkowner")]
    [CommandDescription("Check the owner of a structure, vehicle, or barricade.")]
    [RegisterCommandPermission("uessentials.checkowner")]
    [CommandAlias("co")]
    public class CommandCheckOwner : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandCheckOwner(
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

            await CheckPermissionAsync("uessentials.checkowner");

            await UniTask.SwitchToMainThread();

            var look = user.Player.Player.look;
            if (Physics.Raycast(look.aim.position, look.aim.forward, out var hit, 10f, RayMasks.BARRICADE | RayMasks.STRUCTURE | RayMasks.VEHICLE))
            {
                ulong owner = 0;
                string type = "Unknown";

                if (hit.transform.CompareTag("Barricade"))
                {
                    var barricade = hit.transform.GetComponent<Interactable2SalvageBarricade>();
                    if (barricade != null)
                    {
                        owner = barricade.owner;
                        type = "Barricade";
                    }
                }
                else if (hit.transform.CompareTag("Structure"))
                {
                    var structure = hit.transform.GetComponent<Interactable2SalvageStructure>();
                    if (structure != null)
                    {
                        owner = structure.owner;
                        type = "Structure";
                    }
                }
                else if (hit.transform.CompareTag("Vehicle"))
                {
                    var vehicle = hit.transform.GetComponent<InteractableVehicle>();
                    if (vehicle != null)
                    {
                        owner = vehicle.lockedOwner.m_SteamID;
                        type = "Vehicle";
                    }
                }

                if (owner != 0)
                {
                    await user.PrintHintAsync(m_StringLocalizer["CHECKOWNER_SUCCESS", owner, type]);
                }
                else
                {
                    await user.PrintHintAsync(m_StringLocalizer["CHECKOWNER_NO_OWNER", type]);
                }
            }
            else
            {
                await user.PrintHintAsync(m_StringLocalizer["CHECKOWNER_LOOKING_NONE"]);
            }
        }
    }
}

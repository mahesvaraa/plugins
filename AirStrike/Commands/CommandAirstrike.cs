using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;
using AirStrike.API;

namespace AirStrike.Commands
{
    [Command("airstrike")]
    [CommandDescription("Calls an airstrike at your position or where you are looking.")]
    public class CommandAirstrike : UnturnedCommand
    {
        private readonly IAirstrikeService m_AirstrikeService;

        public CommandAirstrike(IAirstrikeService airstrikeService, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_AirstrikeService = airstrikeService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedUser = (UnturnedUser)Context.Actor;
            var player = unturnedUser.Player.Player; // Access SDG.Unturned.Player

            Vector3 targetPos;

            // Try to find where the player is looking
            if (Physics.Raycast(player.look.aim.position, player.look.aim.forward, out var hitInfo, 2048f, RayMasks.DAMAGE_CLIENT))
            {
                targetPos = hitInfo.point;
            }
            else
            {
                targetPos = player.transform.position;
            }

            m_AirstrikeService.CallAirstrike(targetPos, player.channel.owner);
            await UniTask.CompletedTask;
        }
    }
}

using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using UnityEngine;

namespace MegaPunch
{
    [Command("punch")]
    [CommandAlias("ability")]
    [CommandAlias("zpunch")]
    [CommandDescription("Choose or disable your zombie punch ability")]
    [CommandSyntax("[boulder | acid | spark | stomp | off]")]
    public class CommandPunch : UnturnedCommand
    {
        public CommandPunch(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("This command can only be executed by a player in-game.");
                return;
            }

            ulong steamId = user.Player.Player.channel.owner.playerID.steamID.m_SteamID;
            var currentAbility = MegaPunchPlugin.Instance.GetPlayerAbility(steamId);

            if (Context.Parameters.Count == 0)
            {
                await user.PrintMessageAsync($"[MegaPunch] Your current ability: <color=yellow>{currentAbility}</color>");
                await user.PrintMessageAsync("Usage: /punch <boulder | acid | spark | stomp | off>");
                return;
            }

            string arg = Context.Parameters[0].ToLowerInvariant();
            PunchAbility selected;

            switch (arg)
            {
                case "boulder":
                case "rock":
                case "mega":
                    selected = PunchAbility.Boulder;
                    break;

                case "acid":
                case "spit":
                    selected = PunchAbility.Acid;
                    break;

                case "spark":
                case "lightning":
                case "electric":
                    selected = PunchAbility.Spark;
                    break;

                case "stomp":
                case "shockwave":
                case "ground":
                    selected = PunchAbility.Stomp;
                    break;

                case "off":
                case "none":
                case "disable":
                case "0":
                    selected = PunchAbility.None;
                    break;

                default:
                    await user.PrintMessageAsync($"<color=red>Unknown ability '{arg}'.</color> Available: boulder, acid, spark, stomp, off");
                    return;
            }

            MegaPunchPlugin.Instance.SetPlayerAbility(steamId, selected);

            if (selected == PunchAbility.None)
            {
                await user.PrintMessageAsync("[MegaPunch] Zombie punch <color=red>disabled</color>. You now have normal punches.");
            }
            else
            {
                await user.PrintMessageAsync($"[MegaPunch] Zombie punch set to: <color=green>{selected}</color>!");
            }
        }
    }
}

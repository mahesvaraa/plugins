using EzVaults.Enums;
using Microsoft.Extensions.Logging;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Command = OpenMod.Core.Commands.Command;

namespace EzVaults.Commands
{
    [Command("vaults")]
    [CommandAlias("lockers")]
    public class VaultsCommand : Command
    {
        private readonly EzVaultsPlugin m_Plugin;
        private readonly ILogger<VaultsCommand> m_Logger;

        public VaultsCommand(IServiceProvider serviceProvider, EzVaultsPlugin plugin, ILogger<VaultsCommand> logger) : base(serviceProvider)
        {
            m_Plugin = plugin;
            m_Logger = logger;
        }

        protected override async Task OnExecuteAsync()
        {
            var user = (UnturnedUser)Context.Actor;
            var player = user.Player.Player;

            List<string> PPerms = new List<string>();
            for (int i = 0; i < m_Plugin.Config.Vaulter.Count; i++)
            { 
                if (await user.HasPermissionAsync(m_Plugin.Config.Vaulter[i].Permission)) 
                    PPerms.Add(m_Plugin.Config.Vaulter[i].Name); 
            }

            string Perms = "";
            for (int i = 0; i < PPerms.Count; i++) 
            { 
                Perms += (i == 0 ? "" : ", ") + PPerms[i]; 
            }

            await PrintAsync(m_Plugin.Translate(EResponse.VAULTS.ToString(), PPerms.Count, Perms));
        }
    }
}

using EzVaults.Enums;
using Microsoft.Extensions.Logging;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Threading.Tasks;
using Command = OpenMod.Core.Commands.Command;

namespace EzVaults.Commands
{
    [Command("addvault")]
    [CommandAlias("createvault")]
    public class AddVaultCommand : Command
    {
        private readonly EzVaultsPlugin m_Plugin;
        private readonly ILogger<AddVaultCommand> m_Logger;

        public AddVaultCommand(IServiceProvider serviceProvider, EzVaultsPlugin plugin, ILogger<AddVaultCommand> logger) : base(serviceProvider)
        {
            m_Plugin = plugin;
            m_Logger = logger;
        }

        protected override async Task OnExecuteAsync()
        {
            if (Context.Parameters.Count != 4)
            {
                await PrintAsync("Usage: addvault <name> <permission> <width> <height>");
                return;
            }

            try
            {
                string name = Context.Parameters[0];
                string permission = Context.Parameters[1];
                byte width = byte.Parse(Context.Parameters[2]);
                byte height = byte.Parse(Context.Parameters[3]);

                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(permission) || width == 0 || height == 0)
                {
                    await PrintAsync("Usage: addvault <name> <permission> <width> <height>");
                    return;
                }

                m_Plugin.Config.Vaulter.Add(new Vaulter(name, permission, width, height));
                
                await PrintAsync($"{name} has been created with width {width} and height {height}");
            }
            catch (System.Exception)
            {
                await PrintAsync("Usage: addvault <name> <permission> <width> <height>");
            }
        }
    }
}

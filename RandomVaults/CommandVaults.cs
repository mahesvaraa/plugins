using System;
using System.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.API.Commands;
using Microsoft.Extensions.Localization;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Permissions;

namespace RandomVaults
{
    [Command("vaults")]
    [CommandDescription("Manage random vaults")]
    [CommandSyntax("<respawn|update|clear>")]
    [RegisterCommandPermission("randomvaults.admin")]
    public class CommandVaults : UnturnedCommand
    {
        private readonly IVaultManager m_VaultManager;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandVaults(
            IVaultManager vaultManager,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_VaultManager = vaultManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            string action = await Context.Parameters.GetAsync<string>(0);

            switch (action.ToLower())
            {
                case "respawn":
                    m_VaultManager.RespawnAllVaults();
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["Commands:Vaults:Respawned"]);
                    break;
                case "update":
                    await m_VaultManager.UpdateVaultsAsync();
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["Commands:Vaults:Updated"]);
                    break;
                case "clear":
                    m_VaultManager.ClearAllVaults();
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["Commands:Vaults:Cleared"]);
                    break;
                default:
                    throw new CommandWrongUsageException(Context);
            }
        }
    }
}

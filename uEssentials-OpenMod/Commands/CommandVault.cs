using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Services;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("vault")]
    [CommandDescription("Opens your virtual vault")]
    public class CommandVault : UnturnedCommand
    {
        private readonly IVaultService m_VaultService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly UEssentialsConfiguration m_Configuration;

        public CommandVault(
            IVaultService vaultService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_VaultService = vaultService;
            m_StringLocalizer = stringLocalizer;
            m_Configuration = (UEssentialsConfiguration)serviceProvider.GetService(typeof(UEssentialsConfiguration))!;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            var player = unturnedPlayer.Player;

            var vault = await m_VaultService.GetVaultAsync(unturnedPlayer.SteamId.ToString());
            
            await UniTask.SwitchToMainThread();

            byte width = (byte)m_Configuration.Vault.VaultWidth;
            byte height = (byte)m_Configuration.Vault.VaultHeight;

            if (m_Configuration.Vault.PermissionBasedSizes != null)
            {
                foreach (var permSize in m_Configuration.Vault.PermissionBasedSizes)
                {
                    if (await CheckPermissionAsync(permSize.Permission) == OpenMod.API.Permissions.PermissionGrantResult.Grant)
                    {
                        width = (byte)permSize.Width;
                        height = (byte)permSize.Height;
                        // We continue to find the potentially largest one if the user didn't order them, 
                        // but usually it's better to break if we assume the list is ordered by priority.
                        // Let's just use the last one that matches to allow overrides.
                    }
                }
            }

            if (width < 5) width = 5;
            if (height < 5) height = 5;

            if (vault == null)
            {
                // Create new vault with config size
                vault = new Items(PlayerInventory.STORAGE);
                vault.resize(width, height);
            }
            else if (vault.width != width || vault.height != height)
            {
                // Resize existing vault to match config
                vault.resize(width, height);
            }

            // Open the vault for the player
            player.inventory.updateItems(PlayerInventory.STORAGE, vault);
            player.inventory.sendStorage();
            
            await UniTask.SwitchToThreadPool();

            m_VaultService.SetVaultOpen(unturnedPlayer.SteamId.ToString(), vault);
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vault:opened"]);
        }
    }
}

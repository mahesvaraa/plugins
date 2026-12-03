#nullable enable
using System.Threading.Tasks;
using OpenMod.API.Permissions;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using System;

namespace UEssentialsOpenMod.Extensions
{
    public static class PermissionExtensions
    {
        public static async Task<bool> HasPermissionAsync(this UnturnedPlayer player, string permission)
        {
            var userDirectory = UEssentialsOpenMod.Helpers.Service.GetService<IUnturnedUserDirectory>();
            var user = userDirectory?.GetUser(player.Player);
            if (user == null) return false;
            return await HasPermissionAsync(user, permission);
        }

        public static async Task<bool> HasPermissionAsync(this IPermissionActor actor, string permission)
        {
            if (actor == null) return false;

            try
            {
                // Try with plugin prefix first if not present
                if (!permission.Contains(":"))
                {
                    var prefixedPermission = $"UEssentialsOpenMod:{permission}";
                    var result = await UEssentialsOpenMod.Helpers.Service.PermissionChecker.CheckPermissionAsync(actor, prefixedPermission);
                    if (result == PermissionGrantResult.Grant) return true;
                }

                return await UEssentialsOpenMod.Helpers.Service.PermissionChecker.CheckPermissionAsync(actor, permission) == PermissionGrantResult.Grant;
            }
            catch (Exception)
            {
                // If checking permission fails (e.g. not registered), we return false instead of crashing the command
                return false;
            }
        }
    }
}

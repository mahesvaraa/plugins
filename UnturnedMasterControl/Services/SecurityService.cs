using System;
using OpenMod.API.Permissions;
using OpenMod.API.Users;
using OpenMod.API.Commands;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace UnturnedMasterControl.Services
{
    public interface ISecurityService
    {
        UniTask<bool> HasAccessAsync(ICommandActor actor, string category, string parameter = null);
        UniTask<string> GetRoleAsync(ICommandActor actor);
    }

    public class SecurityService : ISecurityService
    {
        private readonly IPermissionChecker _permissionChecker;

        public SecurityService(IPermissionChecker permissionChecker)
        {
            _permissionChecker = permissionChecker;
        }

        public async UniTask<bool> HasAccessAsync(ICommandActor actor, string category, string parameter = null)
        {
            // Admin has access to everything
            if (await _permissionChecker.CheckPermissionAsync(actor, "mastercontrol.admin") == PermissionGrantResult.Grant)
            {
                return true;
            }

            // Moderator has access to most categories
            if (await _permissionChecker.CheckPermissionAsync(actor, "mastercontrol.moderator") == PermissionGrantResult.Grant)
            {
                // Moderators can't change sensitive settings like database or performance
                if (category.Equals("Database", StringComparison.OrdinalIgnoreCase) || 
                    category.Equals("Performance", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                return true;
            }

            // VIP has limited access (e.g., only viewing or very specific parameters)
            if (await _permissionChecker.CheckPermissionAsync(actor, "mastercontrol.vip") == PermissionGrantResult.Grant)
            {
                // Example: VIP can only change environment parameters
                return category.Equals("Environment", StringComparison.OrdinalIgnoreCase);
            }

            // Default has no access by default
            return false;
        }

        public async UniTask<string> GetRoleAsync(ICommandActor actor)
        {
            if (await _permissionChecker.CheckPermissionAsync(actor, "mastercontrol.admin") == PermissionGrantResult.Grant)
                return "Admin";
            if (await _permissionChecker.CheckPermissionAsync(actor, "mastercontrol.moderator") == PermissionGrantResult.Grant)
                return "Moderator";
            if (await _permissionChecker.CheckPermissionAsync(actor, "mastercontrol.vip") == PermissionGrantResult.Grant)
                return "VIP";
            return "Default";
        }
    }
}

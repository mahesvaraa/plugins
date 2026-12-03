using System;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using Microsoft.Extensions.DependencyInjection;
using KnockbackPlugin;
using UnityEngine;

namespace KnockbackPlugin.Commands
{
    [Command("knockback")]
    [CommandAlias("kb")]
    [CommandSyntax("<force|radius|enabled> <value>")]
    [CommandDescription("Configure knockback settings. Usage: /knockback force 2500, /knockback radius 12, /knockback enabled true/false")]
    public class KnockbackCommand : UnturnedCommand
    {
        public KnockbackCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Length != 2)
                throw new CommandWrongUsageException("Usage: /knockback <force|radius|enabled> <value>");

            string parameter = Context.Parameters[0].ToLower();
            string valueStr = Context.Parameters[1];
            
            // Находим компонент KnockbackHandler
            var knockbackHandler = FindKnockbackHandler();
            if (knockbackHandler == null)
                throw new UserFriendlyException("Knockback handler not found. Is the plugin loaded correctly?");

            switch (parameter)
            {
                case "force":
                    if (!float.TryParse(valueStr, out float force) || force < 0)
                        throw new UserFriendlyException("Force must be a positive number.");
                    
                    knockbackHandler.SetKnockbackForce(force);
                    await PrintAsync($"Knockback force set to {force}");
                    break;

                case "radius":
                    if (!float.TryParse(valueStr, out float radius) || radius < 1 || radius > 50)
                        throw new UserFriendlyException("Radius must be a number between 1 and 50.");
                    
                    knockbackHandler.SetKnockbackRadius(radius);
                    await PrintAsync($"Knockback radius set to {radius} meters");
                    break;

                case "enabled":
                    if (!bool.TryParse(valueStr, out bool enabled))
                        throw new UserFriendlyException("Enabled must be true or false.");
                    
                    knockbackHandler.SetEnabled(enabled);
                    await PrintAsync($"Knockback plugin {(enabled ? "enabled" : "disabled")}");
                    break;

                default:
                    throw new CommandWrongUsageException("Invalid parameter. Use 'force', 'radius', or 'enabled'.");
            }
        }

        private KnockbackHandler FindKnockbackHandler()
        {
            // Ищем все объекты с компонентом KnockbackHandler
            var objects = UnityEngine.Object.FindObjectsOfType<GameObject>();
            foreach (var obj in objects)
            {
                var handler = obj.GetComponent<KnockbackHandler>();
                if (handler != null)
                {
                    return handler;
                }
            }
            return null;
        }
    }
}

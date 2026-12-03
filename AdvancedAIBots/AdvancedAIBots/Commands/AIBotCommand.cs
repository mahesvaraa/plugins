using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AdvancedAIBots.Models;
using AdvancedAIBots.Services;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using OpenMod.API;
using OpenMod.API.Commands;
using OpenMod.API.Plugins;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;

namespace AdvancedAIBots.Commands
{
    [Command("aibot")]
    [CommandDescription("Manage AI bots")]
    [CommandAlias("ai")]
    [CommandSyntax("<spawn|removeall|reload>")]
    public class AIBotCommand : UnturnedCommand
    {
        private readonly IAIBotManager m_BotManager;
        private readonly IPluginAccessor<AdvancedAIBotsPlugin> m_PluginAccessor;
        private readonly IRuntime m_Runtime;

        public AIBotCommand(
            IAIBotManager botManager,
            IPluginAccessor<AdvancedAIBotsPlugin> pluginAccessor,
            IRuntime runtime,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_BotManager = botManager;
            m_PluginAccessor = pluginAccessor;
            m_Runtime = runtime;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            string action = Context.Parameters[0].ToLower();

            switch (action)
            {
                case "spawn":
                    await HandleSpawn();
                    break;
                case "removeall":
                    HandleRemoveAll();
                    break;
                case "reload":
                    await HandleReload();
                    break;
                default:
                    throw new CommandWrongUsageException(Context);
            }
        }

        private async UniTask HandleSpawn()
        {
            if (Context.Parameters.Count < 2)
            {
                await Context.Actor.PrintMessageAsync("Usage: /aibot spawn <profileId>");
                return;
            }

            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("This command can only be used by players.");
                return;
            }

            string profileId = Context.Parameters[1];
            var plugin = m_PluginAccessor.Instance;
            if (plugin == null) return;

            var config = plugin.Configuration.Get<AIBotConfiguration>();
            
            if (config == null)
            {
                await Context.Actor.PrintMessageAsync("Error: Configuration is null.");
                return;
            }

            if (config.Profiles == null)
            {
                await Context.Actor.PrintMessageAsync("Error: Profiles list is null.");
                return;
            }

            if (!config.Profiles.Any())
            {
                await Context.Actor.PrintMessageAsync("Error: Profiles list is empty.");
                return;
            }

            var profile = config.Profiles.FirstOrDefault(p => p.Id.Equals(profileId, StringComparison.OrdinalIgnoreCase));

            if (profile == null)
            {
                await Context.Actor.PrintMessageAsync($"Profile '{profileId}' not found.");
                await Context.Actor.PrintMessageAsync($"Available profiles: {string.Join(", ", config.Profiles.Select(p => p.Id))}");
                return;
            }

            Vector3 position = user.Player.Player.transform.position;
            float rotation = user.Player.Player.transform.rotation.eulerAngles.y;

            await m_BotManager.SpawnBotAsync(profile, position, rotation);
            await Context.Actor.PrintMessageAsync($"Spawned bot with profile '{profileId}'.");
        }

        private void HandleRemoveAll()
        {
            m_BotManager.RemoveAllBots();
            Context.Actor.PrintMessageAsync("Removed all AI bots.").AsUniTask().Forget();
        }

        private async UniTask HandleReload()
        {
            await Context.Actor.PrintMessageAsync("Reloading configuration...");
            await m_Runtime.PerformSoftReloadAsync();
            await Context.Actor.PrintMessageAsync("Configuration reloaded.");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Plugins;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using Color = System.Drawing.Color;

namespace DynamicNPC
{
    [Command("npcdebug")]
    [CommandDescription("Debug command for DynamicNPC")]
    public class CommandNpcDebug : UnturnedCommand
    {
        private readonly INPCManager m_NpcManager;
        private readonly IPluginAccessor<DynamicNPCPlugin> m_PluginAccessor;

        public CommandNpcDebug(
            INPCManager npcManager,
            IPluginAccessor<DynamicNPCPlugin> pluginAccessor,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_NpcManager = npcManager;
            m_PluginAccessor = pluginAccessor;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = (UnturnedUser)Context.Actor;
            var config = m_PluginAccessor.Instance.Configuration.Get<DynamicNPCConfiguration>();
            if (config == null || config.Npcs == null || config.Npcs.Count == 0)
            {
                await user.PrintMessageAsync("Config is empty or null!", Color.Red);
            }
            else
            {
                await user.PrintMessageAsync($"Config has {config.Npcs.Count} NPCs.", Color.Green);
                foreach (var npc in config.Npcs)
                {
                    await user.PrintMessageAsync($"- {npc.Id}: {npc.PlayerName} at {npc.Position.X}, {npc.Position.Y}, {npc.Position.Z}", Color.Yellow);
                }
            }

            await user.PrintMessageAsync("Scanning for spawned NPCs...", Color.Cyan);
            int count = 0;
            foreach (var client in Provider.clients)
            {
                if (client.playerID.steamID.m_SteamID >= 2000000000)
                {
                    count++;
                    await user.PrintMessageAsync($"Found NPC: {client.playerID.playerName} ({client.playerID.steamID}) at {client.player.transform.position}", Color.White);
                }
            }
            await user.PrintMessageAsync($"Total NPCs found: {count}", Color.Cyan);
        }
    }
}

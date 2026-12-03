#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Commands;
using OpenMod.API.Ioc;
using OpenMod.Core.Commands;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Commands
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class TextCommandSource : ICommandSource
    {
        private readonly IConfiguration m_Configuration;
        private readonly IServiceProvider m_ServiceProvider;
        private readonly List<ICommandRegistration> m_Commands;

        public string Id => "uEssentialsTextCommands";

        public TextCommandSource(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            m_Configuration = configuration;
            m_ServiceProvider = serviceProvider;
            m_Commands = new List<ICommandRegistration>();
        }

        public void Reload()
        {
            m_Commands.Clear();

            var plugin = m_ServiceProvider.GetService<UEssentialsOpenModPlugin>();
            if (plugin == null)
            {
                return;
            }

            var config = plugin.Configuration.Get<UEssentialsConfiguration>() ?? new UEssentialsConfiguration();
            if (!config.EnableTextCommands)
            {
                return;
            }

            foreach (var commandData in config.TextCommands.Commands)
            {
                var registration = new TextCommandRegistration(plugin, commandData);
                m_Commands.Add(registration);
            }
        }

        public async Task<IReadOnlyCollection<ICommandRegistration>> GetCommandsAsync()
        {
            if (m_Commands.Count == 0)
            {
                Reload();
            }
            return await Task.FromResult<IReadOnlyCollection<ICommandRegistration>>(m_Commands);
        }
    }

    public class TextCommandRegistration : ICommandRegistration
    {
        private readonly TextCommandData m_CommandData;

        public TextCommandRegistration(UEssentialsOpenModPlugin plugin, TextCommandData commandData)
        {
            Component = plugin;
            m_CommandData = commandData;
            Id = $"uEssentials.TextCommand.{commandData.Name}";
            Name = commandData.Name;
            Aliases = new List<string>();
            PermissionRegistrations = new List<OpenMod.API.Permissions.IPermissionRegistration>();
            Description = $"Text command: {commandData.Name}";
        }

        public OpenMod.API.IOpenModComponent Component { get; }
        public string Id { get; }
        public string Name { get; }
        public IReadOnlyCollection<string>? Aliases { get; }
        public IReadOnlyCollection<OpenMod.API.Permissions.IPermissionRegistration>? PermissionRegistrations { get; }
        public string? Description { get; }
        public string? Syntax => null;
        public OpenMod.API.Prioritization.Priority Priority => OpenMod.API.Prioritization.Priority.Normal;
        public string? ParentId => null;
        public bool IsEnabled => true;

        public bool SupportsActor(OpenMod.API.Commands.ICommandActor actor) => true;

        public ICommand Instantiate(IServiceProvider serviceProvider)
        {
            return ActivatorUtilities.CreateInstance<TextCommand>(serviceProvider, m_CommandData);
        }
    }
}

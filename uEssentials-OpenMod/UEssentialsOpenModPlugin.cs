#nullable enable
using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Commands;
using OpenMod.API.Eventing;
using OpenMod.API.Plugins;
using OpenMod.Core.Plugins;
using OpenMod.Core.Localization;
using OpenMod.Core.Commands;
using OpenMod.Core.Commands.Events;
using OpenMod.Core.Patching;
using OpenMod.Extensions.Economy.Abstractions;
using OpenMod.Unturned.Players.Life.Events;
using OpenMod.Unturned.Plugins;
using OpenMod.Unturned.Users;
using OpenMod.Unturned.Users.Events;
using SDG.Unturned;
using UEssentialsOpenMod.Commands;
using UEssentialsOpenMod.Modules.Warp.Commands;
using UEssentialsOpenMod.Modules.Warp.Services;
using UEssentialsOpenMod.Modules.Kit.Commands;
using UEssentialsOpenMod.Modules.Kit.Services;
using UEssentialsOpenMod.Polls;
using UEssentialsOpenMod.Modules.Player.Services;
using UEssentialsOpenMod.API;
using UEssentialsOpenMod.Configuration;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Patches;
using Cysharp.Threading.Tasks;
using Autofac;

[assembly: PluginMetadata("UEssentialsOpenMod", DisplayName = "UEssentialsOpenMod", Description = "Порт uEssentials для OpenMod")]

namespace UEssentialsOpenMod
{
    public class UEssentialsOpenModPlugin : OpenModUnturnedPlugin
    {
        public static UEssentialsOpenModPlugin Instance { get; private set; } = null!;

        private ICommandExecutor? m_CommandExecutor;
        private IEventBus? m_EventBus;
        private IStringLocalizer? m_StringLocalizer;
        private IUnturnedUserDirectory? m_UnturnedUserDirectory;
        private ICommandStore? m_CommandStore;
        private IEnumerable<IEconomyProvider>? m_EconomyProviders;
        private IKitManager? m_KitManager;
        private IWarpManager? m_WarpManager;
        private IHomeStorage? m_HomeStorage;
        private IChatColorService? m_ChatColorService;
        private IPrivateMessageService? m_PrivateMessageService;
        private IWebResourceManager? m_WebResourceManager;
        private IAutoshutdownService? m_AutoshutdownService;
        private IDayNightService? m_DayNightService;
        private ILogger<UEssentialsOpenModPlugin>? m_Logger;
        private IEconomyProvider? m_SelectedEconomyProvider;
        private string? _translationFolder;
        private string? _dataFolder;
        private string? _modulesFolder;
        private HarmonyLib.Harmony? m_Harmony;
        private readonly List<string> m_RegisteredTextCommandIds = new List<string>();
        private readonly List<IDisposable> m_EventSubscriptions = new List<IDisposable>();
        private readonly CancellationTokenSource m_CancellationTokenSource = new CancellationTokenSource();

        public CancellationToken CancellationToken => m_CancellationTokenSource.Token;

        public UEssentialsOpenModPlugin(
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger = LifetimeScope.Resolve<ILogger<UEssentialsOpenModPlugin>>();
            
            var logger = m_Logger!;

            UEssentialsHints.HintService = LifetimeScope.Resolve<IHintService>();

            // Initialize Harmony
            m_Harmony = new HarmonyLib.Harmony("com.uessentials.openmod");
            m_Harmony.PatchAll(typeof(UEssentialsOpenModPlugin).Assembly);
            logger.LogInformation("Harmony patches applied.");

            m_CommandExecutor = LifetimeScope.Resolve<ICommandExecutor>();
            m_EventBus = LifetimeScope.Resolve<IEventBus>();
            m_UnturnedUserDirectory = LifetimeScope.Resolve<IUnturnedUserDirectory>();
            m_CommandStore = LifetimeScope.Resolve<ICommandStore>();
            m_EconomyProviders = LifetimeScope.Resolve<IEnumerable<IEconomyProvider>>();
            m_KitManager = LifetimeScope.Resolve<IKitManager>();
            m_WarpManager = LifetimeScope.Resolve<IWarpManager>();
            m_HomeStorage = LifetimeScope.Resolve<IHomeStorage>();
            m_ChatColorService = LifetimeScope.Resolve<IChatColorService>();
            m_PrivateMessageService = LifetimeScope.Resolve<IPrivateMessageService>();
            m_WebResourceManager = LifetimeScope.Resolve<IWebResourceManager>();
            m_AutoshutdownService = LifetimeScope.Resolve<IAutoshutdownService>();
            m_DayNightService = LifetimeScope.Resolve<IDayNightService>();
            var inventorySizeService = LifetimeScope.Resolve<IInventorySizeService>();
            inventorySizeService.RegisterPermissions();

            UEssentialsOpenMod.Helpers.Service.Initialize(this.LifetimeScope.Resolve<IServiceProvider>());
            logger.LogInformation("Enabling uEssentials...");
            logger.LogInformation("Plugin version: 1.0.0");
            logger.LogInformation("Author: Terror");

            // Initialize directories FIRST
            _translationFolder = MkDirIfNotExists(Path.Combine(WorkingDirectory, "Translations"));
            _dataFolder = MkDirIfNotExists(Path.Combine(WorkingDirectory, "data"));
            _modulesFolder = MkDirIfNotExists(Path.Combine(WorkingDirectory, "modules"));

            await EnsureTranslationFileExistsAsync("translations.yaml");
            await EnsureTranslationFileExistsAsync("translations.ru.yaml");
            bool createdConfig = await EnsureConfigFileExistsAsync();

            // Cleanup duplicate translations in root
            CleanupDuplicateFile("translations.yaml");
            CleanupDuplicateFile("translations.ru.yaml");
            CleanupDuplicateFile("en.yaml");
            CleanupDuplicateFile("ru.yaml");
            CleanupDuplicateFile("UEssentialsOpenMod.Translations.en.yaml");
            CleanupDuplicateFile("UEssentialsOpenMod.Translations.ru.yaml");

            // Cleanup data files in root (moved to data folder)
            CleanupDataFile("kits.json");
            CleanupDataFile("warps.json");
            CleanupDataFile("homes.json");
            CleanupDataFile("kit_cooldowns.json");

            // Initialize localizer AFTER directories are ready
            m_StringLocalizer = LifetimeScope.Resolve<IStringLocalizerFactory>().Create("translations", _translationFolder);
            var stringLocalizer = m_StringLocalizer!;

            if (createdConfig)
            {
                // If we created the config, we need to make sure OpenMod reloads it
                // We can't easily force a reload of the IConfiguration, but we can try to re-bind it
                logger.LogInformation("Re-binding configuration after creation...");
            }

            var config = Configuration.Get<UEssentialsConfiguration>();
            if (config == null)
            {
                logger.LogWarning("Configuration returned null. Using default configuration.");
                config = new UEssentialsConfiguration();
            }
            
            // Re-bind configuration to ensure it's loaded correctly
            Configuration.Bind(config);

            // Initialize patches
            UEssentialsBuildingPatches.Initialize(Configuration, m_StringLocalizer);

            logger.LogInformation("Plugin directories and translations initialized.");

            var serverFrameRate = config.ServerFrameRate;
            if (serverFrameRate > 0)
            {
                UnityEngine.Application.targetFrameRate = serverFrameRate;
                SDG.Unturned.GraphicsSettings.ApplyVSyncAndTargetFrameRate();
                logger.LogInformation($"Server frame rate set to: {serverFrameRate}");
            }

            // Subscriptions
            m_EventSubscriptions.Add(m_EventBus.Subscribe<CommandExecutingEvent>(this, (sp, sender, @event) => OnCommandExecuting(sender, @event)));

            if (config.EnableJoinLeaveMessage)
            {
                m_EventSubscriptions.Add(m_EventBus.Subscribe<UnturnedUserConnectedEvent>(this, (sp, sender, @event) => OnUnturnedUserConnected(sender, @event)));
                m_EventSubscriptions.Add(m_EventBus.Subscribe<UnturnedUserDisconnectedEvent>(this, (sp, sender, @event) => OnUnturnedUserDisconnected(sender, @event)));
            }

            if (config.EnableDeathMessages)
            {
                m_EventSubscriptions.Add(m_EventBus.Subscribe<UnturnedPlayerDeathEvent>(this, (sp, sender, @event) => OnUnturnedPlayerDeath(sender, @event)));
            }

            if (config.CloseDoor.Enabled)
            {
                InteractableDoor.OnDoorChanged_Global += OnDoorChangedGlobal;
            }

            // Economy selection
            if (config.Economy.UseUconomy)
            {
                m_SelectedEconomyProvider = m_EconomyProviders.FirstOrDefault(p => p.GetType().Name.Contains("Uconomy"));
            }
            else if (config.Economy.UseXp)
            {
                m_SelectedEconomyProvider = m_EconomyProviders.FirstOrDefault(p => p.GetType() == typeof(Economy.XpEconomyProvider));
            }

            await m_WebResourceManager.LoadWebResourcesAsync();
            await m_HomeStorage.LoadAsync();
            await m_ChatColorService.LoadAsync();
            await m_WarpManager.LoadWarpsAsync();
            await m_KitManager.LoadAsync();
            
            m_AutoshutdownService.StartTimer();
            m_DayNightService.ApplySettings();

            if (m_CommandStore != null)
            {
                await m_CommandStore.InvalidateAsync();
            }

            // Auto Announcer
            if (config.AutoAnnouncer.Enabled && config.AutoAnnouncer.Messages.Length > 0)
            {
                UniTask.Void(async () =>
                {
                    while (!this.CancellationToken.IsCancellationRequested)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(config.AutoAnnouncer.Interval), cancellationToken: this.CancellationToken);

                        await UniTask.SwitchToMainThread();
                        var users = m_UnturnedUserDirectory.GetOnlineUsers().ToList();
                        
                        foreach (var message in config.AutoAnnouncer.Messages)
                        {
                            if (this.CancellationToken.IsCancellationRequested) break;

                            if (UEssentialsHints.HintService != null)
                            {
                                await UEssentialsHints.HintService.BroadcastHintAsync(stringLocalizer[message.Text]);
                            }
                            else
                            {
                                foreach (var user in users)
                                {
                                    await user.PrintMessageAsync(stringLocalizer[message.Text]);
                                }
                            }
                        }
                    }
                });
            }

            logger.LogInformation("uEssentialsOpenMod has been loaded!");
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Logger?.LogInformation("Unloading uEssentials...");

            // Unpatch Harmony
            if (m_Harmony != null)
            {
                m_Harmony.UnpatchAll("com.uessentials.openmod");
                m_Logger?.LogInformation("Harmony patches unapplied.");
            }

            // Deinitialize service helper
            UEssentialsOpenMod.Helpers.Service.Deinitialize();

            // Uninitialize building patches
            UEssentialsBuildingPatches.Uninitialize();

            // Unsubscribe events
            foreach (var subscription in m_EventSubscriptions)
            {
                subscription.Dispose();
            }
            m_EventSubscriptions.Clear();

            // Cancel tasks
            m_CancellationTokenSource.Cancel();

            // Unsubscribe global events
            InteractableDoor.OnDoorChanged_Global -= OnDoorChangedGlobal;

            m_Logger?.LogInformation("uEssentials unloaded.");
            await UniTask.CompletedTask;
        }

        private void CleanupDuplicateFile(string fileName)
        {
            var rootFile = Path.Combine(WorkingDirectory, fileName);
            if (File.Exists(rootFile))
            {
                try
                {
                    File.Delete(rootFile);
                    m_Logger?.LogInformation($"Deleted duplicate file from root: {fileName}");
                }
                catch (Exception ex)
                {
                    m_Logger?.LogWarning($"Failed to delete duplicate file {fileName}: {ex.Message}");
                }
            }
        }

        private void CleanupDataFile(string fileName)
        {
            var rootFile = Path.Combine(WorkingDirectory, fileName);
            var dataFile = Path.Combine(WorkingDirectory, "data", fileName);

            if (File.Exists(rootFile))
            {
                try
                {
                    if (!File.Exists(dataFile))
                    {
                        File.Move(rootFile, dataFile);
                        m_Logger?.LogInformation($"Moved data file to data folder: {fileName}");
                    }
                    else
                    {
                        File.Delete(rootFile);
                        m_Logger?.LogInformation($"Deleted duplicate data file from root (already exists in data/): {fileName}");
                    }
                }
                catch (Exception ex)
                {
                    m_Logger?.LogWarning($"Failed to cleanup data file {fileName}: {ex.Message}");
                }
            }
        }

        private string MkDirIfNotExists(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                m_Logger?.LogInformation($"Created directory: {path}");
            }
            return path;
        }

        private void OnDoorChangedGlobal(InteractableDoor door)
        {
            var config = Configuration.Get<UEssentialsConfiguration>();
            if (config != null && config.CloseDoor.Enabled && door.isOpen)
            {
                UniTask.Void(async (cancellationToken) =>
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(config.CloseDoor.Delay), cancellationToken: cancellationToken);
                    
                    if (door != null && door.isOpen)
                    {
                        await UniTask.SwitchToMainThread();
                        BarricadeManager.ServerSetDoorOpen(door, false);
                    }
                }, this.CancellationToken);
            }
        }

        private async Task OnCommandExecuting(object? sender, CommandExecutingEvent @event)
        {
            var config = Configuration.Get<UEssentialsConfiguration>();
            var commandName = @event.CommandContext.CommandRegistration?.Name;
            if (config != null && commandName != null && config.DisabledCommands.Contains(commandName, StringComparer.OrdinalIgnoreCase))
            {
                @event.IsCancelled = true;
                if (@event.Actor != null && m_StringLocalizer != null)
                {
                    await @event.Actor.PrintHintAsync(m_StringLocalizer["CommandDisabled"]);
                }
            }
        }

        private async UniTask<bool> EnsureConfigFileExistsAsync()
        {
            var configFile = Path.Combine(WorkingDirectory, "config.yaml");
            if (!File.Exists(configFile))
            {
                var assembly = typeof(UEssentialsOpenModPlugin).Assembly;
                var resourceName = "UEssentialsOpenMod.config.yaml";
                
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        using (var fileStream = File.Create(configFile))
                        {
                            await stream.CopyToAsync(fileStream);
                        }
                        m_Logger?.LogInformation("Default config.yaml created.");
                        return true;
                    }
                    else
                    {
                        m_Logger?.LogWarning($"Could not find embedded resource: {resourceName}");
                        // Log all available resources for debugging
                        var resources = assembly.GetManifestResourceNames();
                        m_Logger?.LogDebug("Available resources: " + string.Join(", ", resources));
                    }
                }
            }
            return false;
        }

        private async UniTask EnsureTranslationFileExistsAsync(string fileName)
        {
            var langFile = Path.Combine(WorkingDirectory, "Translations", fileName);
            if (!File.Exists(langFile))
            {
                var assembly = typeof(UEssentialsOpenModPlugin).Assembly;
                // Resource names are based on the logical name defined in .csproj
                var resourceName = fileName == "translations.yaml" 
                    ? "UEssentialsOpenMod.Translations.translations.yaml" 
                    : $"UEssentialsOpenMod.Translations.{fileName}";
                
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        using (var fileStream = File.Create(langFile))
                        {
                            await stream.CopyToAsync(fileStream);
                        }
                        m_Logger?.LogInformation($"Default translation file created: Translations/{fileName}");
                    }
                    else
                    {
                        m_Logger?.LogWarning($"Could not find embedded resource: {resourceName}");
                    }
                }
            }
        }

        private async Task OnUnturnedUserConnected(object? sender, UnturnedUserConnectedEvent @event)
        {
            var config = Configuration.Get<UEssentialsConfiguration>();
            if (config != null && config.EnableJoinLeaveMessage && m_StringLocalizer != null)
            {
                var message = m_StringLocalizer["PLAYER_JOINED", @event.User.DisplayName];
                if (UEssentialsHints.HintService != null)
                {
                    await UEssentialsHints.HintService.BroadcastHintAsync(message);
                }
                else
                {
                    ChatManager.serverSendMessage(message, UnityEngine.Color.white, null, null, EChatMode.SAY, config.Messages.WelcomeMessage.Icon, true);
                }
            }
            await Task.CompletedTask;
        }

        private async Task OnUnturnedUserDisconnected(object? sender, UnturnedUserDisconnectedEvent @event)
        {
            var config = Configuration.Get<UEssentialsConfiguration>();
            if (config != null && config.EnableJoinLeaveMessage && m_StringLocalizer != null)
            {
                var message = m_StringLocalizer["PLAYER_EXITED", @event.User.DisplayName];
                if (UEssentialsHints.HintService != null)
                {
                    await UEssentialsHints.HintService.BroadcastHintAsync(message);
                }
                else
                {
                    ChatManager.serverSendMessage(message, UnityEngine.Color.white, null, null, EChatMode.SAY, config.Messages.LeaveMessage.Icon, true);
                }
            }
            await Task.CompletedTask;
        }

        private async Task OnUnturnedPlayerDeath(object? sender, UnturnedPlayerDeathEvent @event)
        {
            var config = Configuration.Get<UEssentialsConfiguration>();
            if (config != null && config.EnableDeathMessages && m_StringLocalizer != null)
            {
                string killerName = "Unknown";
                var killerPlayer = PlayerTool.getPlayer(@event.Instigator);
                if (killerPlayer != null)
                {
                    killerName = killerPlayer.channel.owner.playerID.characterName;
                }

                string limbKey = $"LIMB_{@event.Limb.ToString().ToUpperInvariant()}";
                string limbName = m_StringLocalizer[limbKey];

                string deathKey = $"DEATH_{@event.DeathCause.ToString().ToUpperInvariant()}";
                LocalizedString deathMessage;

                string victimName = @event.Player.Player.channel.owner.playerID.characterName;

                if (@event.DeathCause == EDeathCause.GUN || @event.DeathCause == EDeathCause.MELEE || @event.DeathCause == EDeathCause.PUNCH)
                {
                    deathMessage = m_StringLocalizer[deathKey, victimName, limbName, killerName];
                }
                else if (@event.DeathCause == EDeathCause.ROADKILL)
                {
                    deathMessage = m_StringLocalizer[deathKey, killerName, victimName];
                }
                else
                {
                    deathMessage = m_StringLocalizer[deathKey, victimName];
                }

                if (UEssentialsHints.HintService != null)
                {
                    await UEssentialsHints.HintService.BroadcastHintAsync(deathMessage);
                }
                else
                {
                    ChatManager.serverSendMessage(deathMessage, UnityEngine.Color.white, null, null, EChatMode.SAY, config.Messages.DeathMessage.Icon, true);
                }
            }
            await Task.CompletedTask;
        }
    }
}


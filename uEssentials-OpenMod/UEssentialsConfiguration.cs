#nullable enable
using System.Collections.Generic;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod
{
    public class UEssentialsConfiguration
    {
        public string Locale { get; set; } = "en";
        public bool Debug { get; set; } = false;
        public PrivateMessageSettings PrivateMessage { get; set; } = new PrivateMessageSettings();
        public bool OldFormatMessages { get; set; } = false;
        public bool UnfreezeOnDeath { get; set; } = true;
        public bool UnfreezeOnQuit { get; set; } = true;
        public bool EnableTextCommands { get; set; } = true;
        public bool EnableDeathMessages { get; set; } = true;
        public bool EnableJoinLeaveMessage { get; set; } = true;
        public bool ShowPermissionOnErrorMessage { get; set; } = true;
        public bool SaveCommandCooldowns { get; set; } = false;
        public bool Allow_Structures_Buildings { get; set; } = true;
        public bool Allow_Barricades_Buildings { get; set; } = true;
        public int ServerFrameRate { get; set; } = -1;
        public int BackDelay { get; set; } = 10;
        public ushort ItemSpawnLimit { get; set; } = 10;
        public int AmmoCommandSpawnLimit { get; set; } = 10;
        public AutoCloseDoor CloseDoor { get; set; } = new AutoCloseDoor();
        public AntiSpamSettings AntiSpam { get; set; } = new AntiSpamSettings();
        public HomeCommandSettings Home { get; set; } = new HomeCommandSettings();
        public WarpCommandSettings Warp { get; set; } = new WarpCommandSettings();
        public VehicleFeaturesSettings VehicleFeatures { get; set; } = new VehicleFeaturesSettings();
        public ItemFeaturesSettings ItemFeatures { get; set; } = new ItemFeaturesSettings();
        public BuildingRestrictionsSettings BuildingRestrictions { get; set; } = new BuildingRestrictionsSettings();
        public MessageSettings Messages { get; set; } = new MessageSettings();
        public HintSettings Hints { get; set; } = new HintSettings();


        public PollSettings Polls { get; set; } = new PollSettings();
        public KitSettings Kit { get; set; } = new KitSettings();
        public TpaSettings Tpa { get; set; } = new TpaSettings();
        public EconomySettings Economy { get; set; } = new EconomySettings();
        public VaultSettings Vault { get; set; } = new VaultSettings();
        public AirdropSettings Airdrop { get; set; } = new AirdropSettings();
        public BaseSettings Base { get; set; } = new BaseSettings();
        public AuditSettings Audit { get; set; } = new AuditSettings();
        public AutoAnnouncerSettings AutoAnnouncer { get; set; } = new AutoAnnouncerSettings();
        public AutoCommandsSettings AutoCommands { get; set; } = new AutoCommandsSettings();
        public TextCommandsConfiguration TextCommands { get; set; } = new TextCommandsConfiguration();
        public WebResourcesConfig WebResources { get; set; } = new WebResourcesConfig();
        public HashSet<ushort> GiveItemBlacklist { get; set; } = new HashSet<ushort>();
        public HashSet<ushort> UseItemBlacklist { get; set; } = new HashSet<ushort>();
        public HashSet<ushort> CraftItemBlacklist { get; set; } = new HashSet<ushort>();
        public HashSet<ushort> SpawnItemBlacklist { get; set; } = new HashSet<ushort>();
        public HashSet<ushort> VehicleBlacklist { get; set; } = new HashSet<ushort>();
        public HashSet<string> EnabledSystems { get; set; } = new HashSet<string>(System.StringComparer.InvariantCultureIgnoreCase) { "kits", "warps" };
        public HashSet<string> CommandsToOverride { get; set; } = new HashSet<string>(System.StringComparer.InvariantCultureIgnoreCase);
        public List<string> DisabledCommands { get; set; } = new List<string>();
        public SpawnProtectionSettings SpawnProtection { get; set; } = new SpawnProtectionSettings();
        public ReservedSlotsSettings ReservedSlots { get; set; } = new ReservedSlotsSettings();
        public DayNightCycleSettings DayNightCycle { get; set; } = new DayNightCycleSettings();
        public AutoshutdownSettings Autoshutdown { get; set; } = new AutoshutdownSettings();
        public InventorySizeSettings InventorySize { get; set; } = new InventorySizeSettings();
        public AdminSettings Admin { get; set; } = new AdminSettings();
        public WildSettings Wild { get; set; } = new WildSettings();

        public GradualRecoverySettings GradualRecovery { get; set; } = new GradualRecoverySettings();

        public class GradualRecoverySettings
        {
            public bool Enabled { get; set; } = false;
            public float HealthPercentPerSecond { get; set; } = 5.0f;
            public float FoodPercentPerSecond { get; set; } = 5.0f;
            public float WaterPercentPerSecond { get; set; } = 5.0f;
            public float VirusPercentPerSecond { get; set; } = 5.0f;
        }

        public class HintSettings
        {
            public bool Enabled { get; set; } = true;
            public int FontSize { get; set; } = 20;
            public float Duration { get; set; } = 3.0f;
        }

        public class WildSettings
        {
            public bool ClearInventory { get; set; } = true;
            public int MaxAttempts { get; set; } = 10;
        }

        public class AdminSettings
        {
            public bool OverrideAccess { get; set; } = true;
            public bool Vision { get; set; } = true;
            public string AccessPermission { get; set; } = "uessentials.admin.access";
            public string VisionPermission { get; set; } = "uessentials.admin.vision";
        }

        public class InventorySizeSettings
        {
            public bool Enabled { get; set; } = false;
            public List<InventorySizePermission> PermissionBasedSizes { get; set; } = new List<InventorySizePermission>();
        }

        public class InventorySizePermission
        {
            public string Permission { get; set; } = "uessentials.inventory.vip";
            public byte BackpackWidth { get; set; } = 10;
            public byte BackpackHeight { get; set; } = 10;
        }

        public class DayNightCycleSettings
        {
            public bool Enabled { get; set; } = false;
            public float DayRatio { get; set; } = 0.9f;
            public uint CycleLength { get; set; } = 3600;
        }

        public class AutoshutdownSettings
        {
            public bool Enabled { get; set; } = false;
            public int ShutdownTime { get; set; } = 86400;
            public int[] WarningTimes { get; set; } = new int[] { 3600, 1800, 600, 300, 60, 10 };
        }

        public class ReservedSlotsSettings
        {
            public bool Enabled { get; set; } = true;
            public int Count { get; set; } = 2;
            public string Permission { get; set; } = "uessentials.reservedslots";
        }

        public class SpawnProtectionSettings
        {
            public bool Enabled { get; set; } = true;
            public int Duration { get; set; } = 5;
        }

        public class WebResourcesConfig
        {
            public bool Enabled { get; set; } = false;
            public string KitConfigName { get; set; } = "Kits";
            public string WarpConfigName { get; set; } = "Warps";
            public string HomeConfigName { get; set; } = "Homes";
            public Dictionary<string, string> URLs { get; set; } = new Dictionary<string, string>
            {
                { "Config", "http://example.com/config.json" },
                { "Kits", "http://example.com/kits.json" }
            };
        }

        public class PrivateMessageSettings
        {
            public bool EnableSpy { get; set; } = false;
            public string FormatFrom { get; set; } = "(From {0}): {1}";
            public string FormatTo { get; set; } = "(To {0}): {1}";
            public string FormatSpy { get; set; } = "<gray>Spy: {0} -> {1}: {2}";
            public string ConsoleDisplayName { get; set; } = "*console*";
        }

        public class AntiSpamSettings
        {
            public bool Enabled { get; set; } = true;
            public int Interval { get; set; } = 3;
        }

        public class AutoCloseDoor
        {
            public bool Enabled { get; set; } = false;
            public int Delay { get; set; } = 5;
        }

        public class HomeCommandSettings
        {
            public int TeleportDelay { get; set; } = 5;
            public bool CancelTeleportWhenMove { get; set; } = true;
        }

        public class WarpCommandSettings
        {
            public int TeleportDelay { get; set; } = 5;
            public bool CancelTeleportWhenMove { get; set; } = false;
            public bool PerWarpPermission { get; set; } = true;
        }

        public class KitSettings
        {
            public bool ShowCost { get; set; } = true;
            public bool ShowCostIfZero { get; set; } = false;
            public string CostFormat { get; set; } = "{0}({1}{2})";
            public uint GlobalCooldown { get; set; } = 0;
            public bool ResetGlobalCooldownWhenDie { get; set; } = false;
        }

        public class TpaSettings
        {
            public bool CancelTeleportWhenMove { get; set; } = true;
            public int ExpireDelay { get; set; } = 10;
            public int TeleportDelay { get; set; } = 5;
        }

        public class EconomySettings
        {
            public bool UseXp { get; set; } = false;
            public bool UseUconomy { get; set; } = false;
            public bool UseAviEconomy { get; set; } = false;
            public string XpCurrency { get; set; } = "Xp";
            public string UconomyCurrency { get; set; } = "$";
        }

        public class VehicleFeaturesSettings
        {
            public bool Enabled { get; set; } = true;
            public bool AutoRefuel { get; set; } = false;
            public bool AutoRepair { get; set; } = false;
            public int RefuelPercentage { get; set; } = 20;
            public int RepairPercentage { get; set; } = 70;
            public int MaxPersonalVehicles { get; set; } = 1;
        }

        public class ItemFeaturesSettings
        {
            public bool Enabled { get; set; } = true;
            public bool AutoReload { get; set; } = false;
            public bool SendAutoReloadMessage { get; set; } = true;
            public bool SendAutoRepairMessage { get; set; } = true;
            public bool AutoRepair { get; set; } = false;
            public int ReloadPercentage { get; set; } = 80;
            public int RepairPercentage { get; set; } = 80;
        }

        public class BuildingRestrictionsSettings
        {
            public bool SendBarricadeDeniedMessage { get; set; } = true;
            public bool SendStructureDeniedMessage { get; set; } = true;
        }

        public class MessageSettings
        {
            public Message WelcomeMessage { get; set; } = new Message
            {
                Text = "Welcome to the server, {player}!",
                Icon = "https://example.com/welcome.png"
            };
            public Message LeaveMessage { get; set; } = new Message
            {
                Text = "{player} has left the server.",
                Icon = "https://example.com/leave.png"
            };
            public Message DeathMessage { get; set; } = new Message
            {
                Text = "{player} has died.",
                Icon = "https://example.com/death.png"
            };
        }

        public class Message
        {
            public string Text { get; set; } = "";
            public string Icon { get; set; } = "";
        }

        public class AutoAnnouncerSettings
        {
            public int Interval { get; set; } = 10;
            public bool Enabled { get; set; } = true;
            public Message[] Messages { get; set; } = new Message[]
            {
                //new Message { Text = "AutoAnnouncer:Message1", Icon = "https://avatars.githubusercontent.com/u/16111599?s=200&v=4.png" },
                //new Message { Text = "AutoAnnouncer:Message2", Icon = "https://avatars.githubusercontent.com/u/16111599?s=200&v=4.png" }
            };
        }

        public class AutoCommandsSettings
        {
            public bool Enabled { get; set; } = false;
            public List<AutoCommand> Commands { get; set; } = new List<AutoCommand>
            {
                new AutoCommand
                {
                    Timer = 120,
                    Commands = new[] { "say \"Be sure to drink your Ovaltine!\" 0 255 255", "item * glue" }
                },
                new AutoCommand
                {
                    Timer = 900,
                    Commands = new[] { "clear v", "respawnvehicles" }
                }
            };
        }

        public class AutoCommand
        {
            public bool RunOnce { get; set; } = false;
            public int Timer { get; set; } = 0;
            public string[] Commands { get; set; } = new string[0];
        }

        public class PollSettings
        {
            public bool EnablePollRunningMessage { get; set; } = true;
            public int PollRunningMessageCooldown { get; set; } = 20;
        }

        public class VaultSettings
        {
            public int VaultWidth { get; set; } = 5;
            public int VaultHeight { get; set; } = 5;
            public int MaxVaultsPerPlayer { get; set; } = 1;
            public bool EnableVStore { get; set; } = true;
            public int MaxStoredVehicles { get; set; } = 3;
            public List<VaultSizePermission> PermissionBasedSizes { get; set; } = new List<VaultSizePermission>();
        }

        public class VaultSizePermission
        {
            public string Permission { get; set; } = "uessentials.vault.size.vip";
            public int Width { get; set; } = 8;
            public int Height { get; set; } = 8;
        }

        public class AirdropSettings
        {
            public bool UseCustomLoot { get; set; } = false;
            public List<AirdropLootItem> CustomLoot { get; set; } = new List<AirdropLootItem>();
            public bool EnableLandmines { get; set; } = false;
            public float LandmineRadius { get; set; } = 7.0f;
            public int LandmineCount { get; set; } = 5;
            public ushort LandmineID { get; set; } = 1374; // Default to standard landmine
        }

        public class AirdropLootItem
        {
            public ushort ItemId { get; set; }
            public int Amount { get; set; } = 1;
            public float Chance { get; set; } = 100f;
        }

        public class BaseSettings
        {
            public int InfoRadius { get; set; } = 30;
            public int RepairRadius { get; set; } = 15;
            public ushort RepairItemId { get; set; } = 69; // Raw Metal
        }

        public class AuditSettings
        {
            public bool Enabled { get; set; } = true;
            public int MaxHistoryEntries { get; set; } = 100;
        }
    }
}
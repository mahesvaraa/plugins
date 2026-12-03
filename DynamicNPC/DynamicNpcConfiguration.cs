using System.Collections.Generic;

namespace DynamicNPC
{
    public class DynamicNPCConfiguration
    {
        public List<NPCConfig> Npcs { get; set; } = new List<NPCConfig>();
        public float GroundOffset { get; set; } = 0.05f;
        public int SpawnAttempts { get; set; } = 10;
        public int SpawnDelayMs { get; set; } = 200;
        public bool DebugLogging { get; set; } = true;
        public InteractionConfig Interaction { get; set; } = new();
    }

    public class InteractionConfig
    {
        public bool EnableProximityHint { get; set; } = true;
        public float InteractionDistance { get; set; } = 2.0f;
        public string InteractionKey { get; set; } = "F";
        public float InteractionCooldown { get; set; } = 2.0f;
    }

    public class NPCConfig
    {
        public string Id { get; set; } = string.Empty;
        public string PlayerName { get; set; } = string.Empty;
        public string CharacterName { get; set; } = string.Empty;
        public PositionConfig Position { get; set; } = new();
        public float Rotation { get; set; }
        public AppearanceConfig Appearance { get; set; } = new();
        public ClothingConfig Clothing { get; set; } = new();
        public ProfileConfig Profile { get; set; } = new();
        public string DialogueGuid { get; set; } = string.Empty;
        public string Pose { get; set; } = "None"; // EPlayerGesture: None, Wave, Salute, Rest, etc.
        public string Stance { get; set; } = "Stand"; // EPlayerStance: Stand, Crouch, Prone, Sitting, etc.
        public bool ZombiesIgnore { get; set; } = true;
        public bool DisableBlood { get; set; } = true;
    }

    public class ProfileConfig
    {
        public string NameColor { get; set; } = "#FFFFFF";
        public string Reputation { get; set; } = "Neutral"; // Neutral, Paragon, Villain, etc. or integer value
        public string MarkerColor { get; set; } = "#FFFFFF";
        public string Skillset { get; set; } = "None"; // EPlayerSkillset: None, Firefighter, Police, etc.
    }

    public class PositionConfig
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float YOffset { get; set; }
    }

    public class AppearanceConfig
    {
        public byte Face { get; set; }
        public byte Hair { get; set; }
        public byte Beard { get; set; }
        public string SkinColor { get; set; } = "#FFFFFF";
        public string HairColor { get; set; } = "#000000";
        public string BeardColor { get; set; } = "#000000";
        public bool IsLeftHanded { get; set; } = false;
    }

    public class ClothingConfig
    {
        public ushort Shirt { get; set; }
        public ushort Pants { get; set; }
        public ushort Hat { get; set; }
        public ushort Backpack { get; set; }
        public ushort Vest { get; set; }
        public ushort Mask { get; set; }
        public ushort Glasses { get; set; }
    }
}

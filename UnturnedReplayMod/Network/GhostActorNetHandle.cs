using SDG.Unturned;
using Steamworks;

namespace UnturnedReplay.Network
{
    /// <summary>
    /// Represents network identifiers and offsets allocated for a single ghost actor in a viewer session.
    /// In Unturned, each player entity occupies a block of 17 consecutive NetIds (BaseNetId + 0..16).
    /// </summary>
    public sealed class GhostActorNetHandle
    {
        public NetId BaseNetId { get; }
        public byte ChannelId { get; }
        public CSteamID FakeSteamId { get; }
        public NetId ActiveUseableNetId { get; set; } = NetId.INVALID;

        // Component NetIds matching Unturned's Player.AssignNetIdBlock:
        public NetId SteamPlayerNetId => BaseNetId;
        public NetId PlayerNetId => GetOffsetNetId(1);
        public NetId TransformNetId => GetOffsetNetId(2);
        public NetId AnimatorNetId => GetOffsetNetId(3);
        public NetId ClothingNetId => GetOffsetNetId(4);
        public NetId CraftingNetId => GetOffsetNetId(5);
        public NetId EquipmentNetId => GetOffsetNetId(6);
        public NetId InputNetId => GetOffsetNetId(7);
        public NetId InteractNetId => GetOffsetNetId(8);
        public NetId InventoryNetId => GetOffsetNetId(9);
        public NetId LifeNetId => GetOffsetNetId(10);
        public NetId LookNetId => GetOffsetNetId(11);
        public NetId MovementNetId => GetOffsetNetId(12);
        public NetId QuestsNetId => GetOffsetNetId(13);
        public NetId SkillsNetId => GetOffsetNetId(14);
        public NetId StanceNetId => GetOffsetNetId(15);
        public NetId VoiceNetId => GetOffsetNetId(16);

        public GhostActorNetHandle(NetId baseNetId, byte channelId, CSteamID fakeSteamId)
        {
            BaseNetId = baseNetId;
            ChannelId = channelId;
            FakeSteamId = fakeSteamId;
        }

        public NetId GetOffsetNetId(uint offset)
        {
            return new NetId(BaseNetId.id + offset);
        }
    }
}

using System;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace UnturnedReplay.Models
{
    /// <summary>
    /// Profile containing an actor's appearance, cosmetics, and starting equipment.
    /// Used when sending EClientMessage.PlayerConnected.
    /// </summary>
    public sealed class ReplayActorProfile
    {
        public ulong OriginalSteamId { get; set; }
        public string PlayerName { get; set; } = "Ghost";
        public string CharacterName { get; set; } = "Ghost";
        public string NickName { get; set; } = "";
        public CSteamID GroupId { get; set; } = CSteamID.Nil;
        public bool IsPro { get; set; } = true;

        public byte Face { get; set; }
        public byte Hair { get; set; }
        public byte Beard { get; set; }
        public Color32 Skin { get; set; } = new Color32(238, 207, 180, 255);
        public Color32 Color { get; set; } = new Color32(80, 60, 40, 255);
        public Color32 MarkerColor { get; set; } = new Color32(255, 255, 255, 255);
        public Color32 BeardColor { get; set; } = new Color32(80, 60, 40, 255);
        public bool IsLeftHanded { get; set; }

        // Steam cosmetics
        public int ShirtItem { get; set; }
        public int PantsItem { get; set; }
        public int HatItem { get; set; }
        public int BackpackItem { get; set; }
        public int VestItem { get; set; }
        public int MaskItem { get; set; }
        public int GlassesItem { get; set; }

        public int[] SkinItems { get; set; } = Array.Empty<int>();
        public string[] SkinTags { get; set; } = Array.Empty<string>();
        public string[] SkinDynamicProps { get; set; } = Array.Empty<string>();

        public EPlayerSkillset Skillset { get; set; } = EPlayerSkillset.NONE;
        public string Language { get; set; } = "English";

        // Initial ingame clothing items
        public Guid ShirtGuid { get; set; } = Guid.Empty;
        public byte ShirtQuality { get; set; } = 100;
        public byte[] ShirtState { get; set; } = Array.Empty<byte>();

        public Guid PantsGuid { get; set; } = Guid.Empty;
        public byte PantsQuality { get; set; } = 100;
        public byte[] PantsState { get; set; } = Array.Empty<byte>();

        public Guid HatGuid { get; set; } = Guid.Empty;
        public byte HatQuality { get; set; } = 100;
        public byte[] HatState { get; set; } = Array.Empty<byte>();

        public Guid BackpackGuid { get; set; } = Guid.Empty;
        public byte BackpackQuality { get; set; } = 100;
        public byte[] BackpackState { get; set; } = Array.Empty<byte>();

        public Guid VestGuid { get; set; } = Guid.Empty;
        public byte VestQuality { get; set; } = 100;
        public byte[] VestState { get; set; } = Array.Empty<byte>();

        public Guid MaskGuid { get; set; } = Guid.Empty;
        public byte MaskQuality { get; set; } = 100;
        public byte[] MaskState { get; set; } = Array.Empty<byte>();

        public Guid GlassesGuid { get; set; } = Guid.Empty;
        public byte GlassesQuality { get; set; } = 100;
        public byte[] GlassesState { get; set; } = Array.Empty<byte>();

        // Initial stance & equipped item
        public EPlayerStance InitialStance { get; set; } = EPlayerStance.STAND;
        public Guid InitialEquipGuid { get; set; } = Guid.Empty;
        public byte InitialEquipQuality { get; set; } = 100;
        public byte[] InitialEquipState { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Captures profile snapshot from a real connected SteamPlayer.
        /// </summary>
        public static ReplayActorProfile CreateFromPlayer(SteamPlayer client)
        {
            var profile = new ReplayActorProfile
            {
                OriginalSteamId = client.playerID.steamID.m_SteamID,
                PlayerName = client.playerID.playerName ?? "Player",
                CharacterName = client.playerID.characterName ?? "Player",
                NickName = client.playerID.nickName ?? "",
                GroupId = client.playerID.group,
                IsPro = client.isPro,
                Face = client.face,
                Hair = client.hair,
                Beard = client.beard,
                Skin = client.skin,
                Color = client.color,
                MarkerColor = client.markerColor,
                BeardColor = client.color,
                IsLeftHanded = client.IsLeftHanded,
                ShirtItem = client.shirtItem,
                PantsItem = client.pantsItem,
                HatItem = client.hatItem,
                BackpackItem = client.backpackItem,
                VestItem = client.vestItem,
                MaskItem = client.maskItem,
                GlassesItem = client.glassesItem,
                SkinItems = client.skinItems != null ? (int[])client.skinItems.Clone() : Array.Empty<int>(),
                SkinTags = client.skinTags != null ? (string[])client.skinTags.Clone() : Array.Empty<string>(),
                SkinDynamicProps = client.skinDynamicProps != null ? (string[])client.skinDynamicProps.Clone() : Array.Empty<string>(),
                Skillset = client.skillset,
                Language = client.language ?? "English"
            };

            var player = client.player;
            if (player != null)
            {
                if (player.stance != null)
                {
                    profile.InitialStance = player.stance.stance;
                }

                if (player.clothing != null)
                {
                    profile.ShirtGuid = player.clothing.shirtAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.shirt) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.ShirtQuality = player.clothing.shirtQuality;
                    profile.ShirtState = player.clothing.shirtState != null ? (byte[])player.clothing.shirtState.Clone() : Array.Empty<byte>();

                    profile.PantsGuid = player.clothing.pantsAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.pants) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.PantsQuality = player.clothing.pantsQuality;
                    profile.PantsState = player.clothing.pantsState != null ? (byte[])player.clothing.pantsState.Clone() : Array.Empty<byte>();

                    profile.HatGuid = player.clothing.hatAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.hat) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.HatQuality = player.clothing.hatQuality;
                    profile.HatState = player.clothing.hatState != null ? (byte[])player.clothing.hatState.Clone() : Array.Empty<byte>();

                    profile.BackpackGuid = player.clothing.backpackAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.backpack) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.BackpackQuality = player.clothing.backpackQuality;
                    profile.BackpackState = player.clothing.backpackState != null ? (byte[])player.clothing.backpackState.Clone() : Array.Empty<byte>();

                    profile.VestGuid = player.clothing.vestAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.vest) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.VestQuality = player.clothing.vestQuality;
                    profile.VestState = player.clothing.vestState != null ? (byte[])player.clothing.vestState.Clone() : Array.Empty<byte>();

                    profile.MaskGuid = player.clothing.maskAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.mask) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.MaskQuality = player.clothing.maskQuality;
                    profile.MaskState = player.clothing.maskState != null ? (byte[])player.clothing.maskState.Clone() : Array.Empty<byte>();

                    profile.GlassesGuid = player.clothing.glassesAsset?.GUID ?? (Assets.find(EAssetType.ITEM, player.clothing.glasses) as ItemAsset)?.GUID ?? Guid.Empty;
                    profile.GlassesQuality = player.clothing.glassesQuality;
                    profile.GlassesState = player.clothing.glassesState != null ? (byte[])player.clothing.glassesState.Clone() : Array.Empty<byte>();
                }

                if (player.equipment != null)
                {
                    var equipAsset = player.equipment.asset ?? (player.equipment.itemID != 0 ? Assets.find(EAssetType.ITEM, player.equipment.itemID) as ItemAsset : null);
                    if (equipAsset != null)
                    {
                        profile.InitialEquipGuid = equipAsset.GUID;
                        profile.InitialEquipQuality = player.equipment.quality;
                        profile.InitialEquipState = player.equipment.state != null ? (byte[])player.equipment.state.Clone() : Array.Empty<byte>();
                    }
                }
            }

            return profile;
        }

        /// <summary>
        /// Deep-clones the actor profile.
        /// </summary>
        public ReplayActorProfile Clone()
        {
            return new ReplayActorProfile
            {
                OriginalSteamId = this.OriginalSteamId,
                PlayerName = this.PlayerName,
                CharacterName = this.CharacterName,
                NickName = this.NickName,
                GroupId = this.GroupId,
                IsPro = this.IsPro,
                Face = this.Face,
                Hair = this.Hair,
                Beard = this.Beard,
                Skin = this.Skin,
                Color = this.Color,
                MarkerColor = this.MarkerColor,
                BeardColor = this.BeardColor,
                IsLeftHanded = this.IsLeftHanded,
                ShirtItem = this.ShirtItem,
                PantsItem = this.PantsItem,
                HatItem = this.HatItem,
                BackpackItem = this.BackpackItem,
                VestItem = this.VestItem,
                MaskItem = this.MaskItem,
                GlassesItem = this.GlassesItem,
                SkinItems = this.SkinItems != null ? (int[])this.SkinItems.Clone() : Array.Empty<int>(),
                SkinTags = this.SkinTags != null ? (string[])this.SkinTags.Clone() : Array.Empty<string>(),
                SkinDynamicProps = this.SkinDynamicProps != null ? (string[])this.SkinDynamicProps.Clone() : Array.Empty<string>(),
                Skillset = this.Skillset,
                Language = this.Language,
                ShirtGuid = this.ShirtGuid,
                ShirtQuality = this.ShirtQuality,
                ShirtState = this.ShirtState != null ? (byte[])this.ShirtState.Clone() : Array.Empty<byte>(),
                PantsGuid = this.PantsGuid,
                PantsQuality = this.PantsQuality,
                PantsState = this.PantsState != null ? (byte[])this.PantsState.Clone() : Array.Empty<byte>(),
                HatGuid = this.HatGuid,
                HatQuality = this.HatQuality,
                HatState = this.HatState != null ? (byte[])this.HatState.Clone() : Array.Empty<byte>(),
                BackpackGuid = this.BackpackGuid,
                BackpackQuality = this.BackpackQuality,
                BackpackState = this.BackpackState != null ? (byte[])this.BackpackState.Clone() : Array.Empty<byte>(),
                VestGuid = this.VestGuid,
                VestQuality = this.VestQuality,
                VestState = this.VestState != null ? (byte[])this.VestState.Clone() : Array.Empty<byte>(),
                MaskGuid = this.MaskGuid,
                MaskQuality = this.MaskQuality,
                MaskState = this.MaskState != null ? (byte[])this.MaskState.Clone() : Array.Empty<byte>(),
                GlassesGuid = this.GlassesGuid,
                GlassesQuality = this.GlassesQuality,
                GlassesState = this.GlassesState != null ? (byte[])this.GlassesState.Clone() : Array.Empty<byte>(),
                InitialStance = this.InitialStance,
                InitialEquipGuid = this.InitialEquipGuid,
                InitialEquipQuality = this.InitialEquipQuality,
                InitialEquipState = this.InitialEquipState != null ? (byte[])this.InitialEquipState.Clone() : Array.Empty<byte>()
            };
        }

        /// <summary>
        /// Updates profile state in-place by applying a discrete event (clothing, stance, equip/dequip).
        /// </summary>
        public void ApplyEvent(ReplayEvent ev)
        {
            switch (ev.Type)
            {
                case ReplayEventType.StanceChanged:
                    InitialStance = (EPlayerStance)ev.ByteData;
                    break;

                case ReplayEventType.Equip:
                    InitialEquipGuid = ev.GuidData;
                    InitialEquipQuality = ev.Quality;
                    InitialEquipState = ev.State != null ? (byte[])ev.State.Clone() : Array.Empty<byte>();
                    break;

                case ReplayEventType.Dequip:
                    InitialEquipGuid = Guid.Empty;
                    InitialEquipQuality = 0;
                    InitialEquipState = Array.Empty<byte>();
                    break;

                case ReplayEventType.ClothingChanged:
                    var slot = (ClothingSlot)ev.ByteData;
                    byte[] s = ev.State != null ? (byte[])ev.State.Clone() : Array.Empty<byte>();
                    switch (slot)
                    {
                        case ClothingSlot.Shirt:
                            ShirtGuid = ev.GuidData;
                            ShirtQuality = ev.Quality;
                            ShirtState = s;
                            break;
                        case ClothingSlot.Pants:
                            PantsGuid = ev.GuidData;
                            PantsQuality = ev.Quality;
                            PantsState = s;
                            break;
                        case ClothingSlot.Hat:
                            HatGuid = ev.GuidData;
                            HatQuality = ev.Quality;
                            HatState = s;
                            break;
                        case ClothingSlot.Backpack:
                            BackpackGuid = ev.GuidData;
                            BackpackQuality = ev.Quality;
                            BackpackState = s;
                            break;
                        case ClothingSlot.Vest:
                            VestGuid = ev.GuidData;
                            VestQuality = ev.Quality;
                            VestState = s;
                            break;
                        case ClothingSlot.Mask:
                            MaskGuid = ev.GuidData;
                            MaskQuality = ev.Quality;
                            MaskState = s;
                            break;
                        case ClothingSlot.Glasses:
                            GlassesGuid = ev.GuidData;
                            GlassesQuality = ev.Quality;
                            GlassesState = s;
                            break;
                    }
                    break;
            }
        }

        /// <summary>
        /// Creates a default dummy profile for testing.
        /// </summary>
        public static ReplayActorProfile CreateDummy(string name = "TestGhost")
        {
            return new ReplayActorProfile
            {
                PlayerName = name,
                CharacterName = name,
                NickName = name,
                IsPro = true
            };
        }
    }
}

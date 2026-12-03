using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using SDG.Unturned;
using Steamworks;
using UnturnedReplay.Models;
using UnityEngine;

namespace UnturnedReplay.Recording
{
    /// <summary>
    /// Binary serializer and deserializer for .ureplay files using GZipStream compression.
    /// File header begins with 4-byte magic 'UREP' followed by a format version uint.
    /// </summary>
    public static class ReplaySerializer
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("UREP");
        public const uint CurrentVersion = 1;

        public static byte[] Serialize(ReplayClip clip)
        {
            using var memoryStream = new MemoryStream();
            using (var bw = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
            {
                // Uncompressed header
                bw.Write(Magic);
                bw.Write(CurrentVersion);

                // Compressed payload
                using (var gzip = new GZipStream(memoryStream, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                using (var payloadWriter = new BinaryWriter(gzip, Encoding.UTF8))
                {
                    WriteClip(payloadWriter, clip);
                }
            }

            return memoryStream.ToArray();
        }

        public static void SaveToFile(ReplayClip clip, string filePath)
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            byte[] bytes = Serialize(clip);
            File.WriteAllBytes(filePath, bytes);
        }

        public static ReplayClip Deserialize(byte[] data)
        {
            using var memoryStream = new MemoryStream(data);
            using var br = new BinaryReader(memoryStream, Encoding.UTF8, leaveOpen: true);

            byte[] magic = br.ReadBytes(4);
            if (Encoding.ASCII.GetString(magic) != "UREP")
            {
                throw new InvalidDataException("Invalid .ureplay file: magic header mismatch.");
            }

            uint version = br.ReadUInt32();
            if (version > CurrentVersion)
            {
                throw new InvalidDataException($"Unsupported .ureplay format version: {version}");
            }

            using var gzip = new GZipStream(memoryStream, CompressionMode.Decompress);
            using var payloadReader = new BinaryReader(gzip, Encoding.UTF8);
            return ReadClip(payloadReader, version);
        }

        public static ReplayClip LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Replay file not found: {filePath}");
            }

            byte[] bytes = File.ReadAllBytes(filePath);
            return Deserialize(bytes);
        }

        private static void WriteClip(BinaryWriter bw, ReplayClip clip)
        {
            bw.Write(clip.ClipId ?? string.Empty);
            bw.Write(clip.Name ?? string.Empty);
            bw.Write(clip.RecordedAt.ToBinary());
            bw.Write(clip.Duration);

            // Actors
            bw.Write((ushort)clip.Actors.Count);
            foreach (var a in clip.Actors)
            {
                WriteProfile(bw, a);
            }

            // Ticks
            bw.Write(clip.Ticks.Count);
            foreach (var tick in clip.Ticks)
            {
                bw.Write(tick.Timestamp);
                bw.Write((ushort)tick.Samples.Length);
                foreach (var sample in tick.Samples)
                {
                    bw.Write(sample.ActorIndex);
                    bw.Write(sample.Position.x);
                    bw.Write(sample.Position.y);
                    bw.Write(sample.Position.z);
                    bw.Write(sample.Pitch);
                    bw.Write(sample.Yaw);
                }
            }

            // Events
            bw.Write(clip.Events.Count);
            foreach (var ev in clip.Events)
            {
                bw.Write(ev.Timestamp);
                bw.Write(ev.ActorIndex);
                bw.Write((byte)ev.Type);
                bw.Write(ev.ByteData);
                bw.Write(ev.ExtraData1);
                bw.Write(ev.ExtraData2);
                bw.Write(ev.BoolData);

                bw.Write(ev.VectorData1.x);
                bw.Write(ev.VectorData1.y);
                bw.Write(ev.VectorData1.z);

                bw.Write(ev.VectorData2.x);
                bw.Write(ev.VectorData2.y);
                bw.Write(ev.VectorData2.z);

                bw.Write(ev.GuidData.ToByteArray());
                bw.Write(ev.Quality);

                if (ev.State != null && ev.State.Length > 0)
                {
                    bw.Write(ev.State.Length);
                    bw.Write(ev.State);
                }
                else
                {
                    bw.Write(0);
                }
            }
        }

        private static ReplayClip ReadClip(BinaryReader br, uint version)
        {
            var clip = new ReplayClip
            {
                ClipId = br.ReadString(),
                Name = br.ReadString(),
                RecordedAt = DateTime.FromBinary(br.ReadInt64()),
                Duration = br.ReadSingle()
            };

            ushort actorCount = br.ReadUInt16();
            clip.Actors = new List<ReplayActorProfile>(actorCount);
            for (int i = 0; i < actorCount; i++)
            {
                clip.Actors.Add(ReadProfile(br));
            }

            int tickCount = br.ReadInt32();
            clip.Ticks = new List<ReplayTick>(tickCount);
            for (int i = 0; i < tickCount; i++)
            {
                float timestamp = br.ReadSingle();
                ushort sampleCount = br.ReadUInt16();
                var samples = new ActorFrameSample[sampleCount];
                for (int s = 0; s < sampleCount; s++)
                {
                    ushort actorIdx = br.ReadUInt16();
                    float x = br.ReadSingle();
                    float y = br.ReadSingle();
                    float z = br.ReadSingle();
                    byte pitch = br.ReadByte();
                    byte yaw = br.ReadByte();
                    samples[s] = new ActorFrameSample(actorIdx, new Vector3(x, y, z), pitch, yaw);
                }
                clip.Ticks.Add(new ReplayTick(timestamp, samples));
            }

            int eventCount = br.ReadInt32();
            clip.Events = new List<ReplayEvent>(eventCount);
            for (int i = 0; i < eventCount; i++)
            {
                var ev = new ReplayEvent
                {
                    Timestamp = br.ReadSingle(),
                    ActorIndex = br.ReadUInt16(),
                    Type = (ReplayEventType)br.ReadByte(),
                    ByteData = br.ReadByte(),
                    ExtraData1 = br.ReadUInt16(),
                    ExtraData2 = br.ReadUInt16(),
                    BoolData = br.ReadBoolean(),
                    VectorData1 = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()),
                    VectorData2 = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()),
                    GuidData = new Guid(br.ReadBytes(16)),
                    Quality = br.ReadByte()
                };

                int stateLen = br.ReadInt32();
                if (stateLen > 0)
                {
                    ev.State = br.ReadBytes(stateLen);
                }
                clip.Events.Add(ev);
            }

            return clip;
        }

        private static void WriteProfile(BinaryWriter bw, ReplayActorProfile a)
        {
            bw.Write(a.OriginalSteamId);
            bw.Write(a.PlayerName ?? string.Empty);
            bw.Write(a.CharacterName ?? string.Empty);
            bw.Write(a.NickName ?? string.Empty);
            bw.Write(a.GroupId.m_SteamID);
            bw.Write(a.IsPro);

            bw.Write(a.Face);
            bw.Write(a.Hair);
            bw.Write(a.Beard);

            bw.Write(a.Skin.r); bw.Write(a.Skin.g); bw.Write(a.Skin.b); bw.Write(a.Skin.a);
            bw.Write(a.Color.r); bw.Write(a.Color.g); bw.Write(a.Color.b); bw.Write(a.Color.a);
            bw.Write(a.MarkerColor.r); bw.Write(a.MarkerColor.g); bw.Write(a.MarkerColor.b); bw.Write(a.MarkerColor.a);
            bw.Write(a.BeardColor.r); bw.Write(a.BeardColor.g); bw.Write(a.BeardColor.b); bw.Write(a.BeardColor.a);

            bw.Write(a.IsLeftHanded);

            bw.Write(a.ShirtItem);
            bw.Write(a.PantsItem);
            bw.Write(a.HatItem);
            bw.Write(a.BackpackItem);
            bw.Write(a.VestItem);
            bw.Write(a.MaskItem);
            bw.Write(a.GlassesItem);

            var skinItems = a.SkinItems ?? Array.Empty<int>();
            bw.Write((byte)skinItems.Length);
            foreach (var item in skinItems) bw.Write(item);

            var skinTags = a.SkinTags ?? Array.Empty<string>();
            bw.Write((byte)skinTags.Length);
            foreach (var tag in skinTags) bw.Write(tag);

            var dynProps = a.SkinDynamicProps ?? Array.Empty<string>();
            bw.Write((byte)dynProps.Length);
            foreach (var prop in dynProps) bw.Write(prop);

            bw.Write((byte)a.Skillset);
            bw.Write(a.Language ?? "English");

            // Initial clothing
            WriteSlot(bw, a.ShirtGuid, a.ShirtQuality, a.ShirtState);
            WriteSlot(bw, a.PantsGuid, a.PantsQuality, a.PantsState);
            WriteSlot(bw, a.HatGuid, a.HatQuality, a.HatState);
            WriteSlot(bw, a.BackpackGuid, a.BackpackQuality, a.BackpackState);
            WriteSlot(bw, a.VestGuid, a.VestQuality, a.VestState);
            WriteSlot(bw, a.MaskGuid, a.MaskQuality, a.MaskState);
            WriteSlot(bw, a.GlassesGuid, a.GlassesQuality, a.GlassesState);

            bw.Write((byte)a.InitialStance);
            WriteSlot(bw, a.InitialEquipGuid, a.InitialEquipQuality, a.InitialEquipState);
        }

        private static ReplayActorProfile ReadProfile(BinaryReader br)
        {
            var a = new ReplayActorProfile
            {
                OriginalSteamId = br.ReadUInt64(),
                PlayerName = br.ReadString(),
                CharacterName = br.ReadString(),
                NickName = br.ReadString(),
                GroupId = new CSteamID(br.ReadUInt64()),
                IsPro = br.ReadBoolean(),
                Face = br.ReadByte(),
                Hair = br.ReadByte(),
                Beard = br.ReadByte(),
                Skin = new Color32(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte()),
                Color = new Color32(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte()),
                MarkerColor = new Color32(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte()),
                BeardColor = new Color32(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte()),
                IsLeftHanded = br.ReadBoolean(),
                ShirtItem = br.ReadInt32(),
                PantsItem = br.ReadInt32(),
                HatItem = br.ReadInt32(),
                BackpackItem = br.ReadInt32(),
                VestItem = br.ReadInt32(),
                MaskItem = br.ReadInt32(),
                GlassesItem = br.ReadInt32()
            };

            byte skinItemsCount = br.ReadByte();
            a.SkinItems = new int[skinItemsCount];
            for (int i = 0; i < skinItemsCount; i++) a.SkinItems[i] = br.ReadInt32();

            byte skinTagsCount = br.ReadByte();
            a.SkinTags = new string[skinTagsCount];
            for (int i = 0; i < skinTagsCount; i++) a.SkinTags[i] = br.ReadString();

            byte dynPropsCount = br.ReadByte();
            a.SkinDynamicProps = new string[dynPropsCount];
            for (int i = 0; i < dynPropsCount; i++) a.SkinDynamicProps[i] = br.ReadString();

            a.Skillset = (EPlayerSkillset)br.ReadByte();
            a.Language = br.ReadString();

            ReadSlot(br, out var shirtG, out var shirtQ, out var shirtS);
            a.ShirtGuid = shirtG; a.ShirtQuality = shirtQ; a.ShirtState = shirtS;

            ReadSlot(br, out var pantsG, out var pantsQ, out var pantsS);
            a.PantsGuid = pantsG; a.PantsQuality = pantsQ; a.PantsState = pantsS;

            ReadSlot(br, out var hatG, out var hatQ, out var hatS);
            a.HatGuid = hatG; a.HatQuality = hatQ; a.HatState = hatS;

            ReadSlot(br, out var bpG, out var bpQ, out var bpS);
            a.BackpackGuid = bpG; a.BackpackQuality = bpQ; a.BackpackState = bpS;

            ReadSlot(br, out var vestG, out var vestQ, out var vestS);
            a.VestGuid = vestG; a.VestQuality = vestQ; a.VestState = vestS;

            ReadSlot(br, out var maskG, out var maskQ, out var maskS);
            a.MaskGuid = maskG; a.MaskQuality = maskQ; a.MaskState = maskS;

            ReadSlot(br, out var glassesG, out var glassesQ, out var glassesS);
            a.GlassesGuid = glassesG; a.GlassesQuality = glassesQ; a.GlassesState = glassesS;

            a.InitialStance = (EPlayerStance)br.ReadByte();
            ReadSlot(br, out var eqG, out var eqQ, out var eqS);
            a.InitialEquipGuid = eqG; a.InitialEquipQuality = eqQ; a.InitialEquipState = eqS;

            return a;
        }

        private static void WriteSlot(BinaryWriter bw, Guid guid, byte quality, byte[]? state)
        {
            bw.Write(guid.ToByteArray());
            bw.Write(quality);
            if (state != null && state.Length > 0)
            {
                bw.Write(state.Length);
                bw.Write(state);
            }
            else
            {
                bw.Write(0);
            }
        }

        private static void ReadSlot(BinaryReader br, out Guid guid, out byte quality, out byte[] state)
        {
            guid = new Guid(br.ReadBytes(16));
            quality = br.ReadByte();
            int len = br.ReadInt32();
            state = len > 0 ? br.ReadBytes(len) : Array.Empty<byte>();
        }
    }
}

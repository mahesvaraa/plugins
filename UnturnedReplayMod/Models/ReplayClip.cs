using System;
using System.Collections.Generic;

namespace UnturnedReplay.Models
{
    /// <summary>
    /// Encapsulates a complete replay recording including actor metadata, ticks, and discrete events.
    /// </summary>
    public sealed class ReplayClip
    {
        public string ClipId { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "Clip";
        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
        public float Duration { get; set; }

        public List<ReplayActorProfile> Actors { get; set; } = new();
        public List<ReplayTick> Ticks { get; set; } = new();
        public List<ReplayEvent> Events { get; set; } = new();

        /// <summary>
        /// Finds actor index by original SteamID. Returns -1 if not found.
        /// </summary>
        public int FindActorIndex(ulong steamId)
        {
            for (int i = 0; i < Actors.Count; i++)
            {
                if (Actors[i].OriginalSteamId == steamId) return i;
            }
            return -1;
        }

        /// <summary>
        /// Gets or adds an actor profile and returns its actor index.
        /// </summary>
        public ushort GetOrAddActor(ReplayActorProfile profile)
        {
            int index = FindActorIndex(profile.OriginalSteamId);
            if (index >= 0) return (ushort)index;

            Actors.Add(profile);
            return (ushort)(Actors.Count - 1);
        }
    }
}

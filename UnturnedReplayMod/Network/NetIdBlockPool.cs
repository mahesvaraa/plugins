using System.Collections.Generic;
using SDG.Unturned;

namespace UnturnedReplay.Network
{
    /// <summary>
    /// Pool for reusing 17-NetId blocks and individual Useable NetIds for replay ghosts.
    /// Unturned has no NetIdRegistry.ReleaseBlock, so we pool allocated IDs to prevent NetId exhaustion.
    /// </summary>
    public static class NetIdBlockPool
    {
        private static readonly Queue<NetId> s_FreeBlocks = new();
        private static readonly Queue<NetId> s_FreeUseables = new();
        private static readonly object s_Lock = new();

        public const uint BlockSize = 17;

        /// <summary>
        /// Claims a block of 17 consecutive NetIds (baseId to baseId + 16).
        /// </summary>
        public static NetId ClaimBlock()
        {
            lock (s_Lock)
            {
                if (s_FreeBlocks.Count > 0)
                {
                    return s_FreeBlocks.Dequeue();
                }

                return NetIdRegistry.ClaimBlock(BlockSize);
            }
        }

        /// <summary>
        /// Returns a block of 17 consecutive NetIds to the pool.
        /// </summary>
        public static void ReleaseBlock(NetId baseId)
        {
            if (baseId.id == 0) return;

            lock (s_Lock)
            {
                s_FreeBlocks.Enqueue(baseId);
            }
        }

        /// <summary>
        /// Claims a single NetId for an equipped item/weapon (Useable).
        /// </summary>
        public static NetId ClaimUseableId()
        {
            lock (s_Lock)
            {
                if (s_FreeUseables.Count > 0)
                {
                    return s_FreeUseables.Dequeue();
                }

                return NetIdRegistry.Claim();
            }
        }

        /// <summary>
        /// Returns an equipped item/weapon NetId to the pool.
        /// </summary>
        public static void ReleaseUseableId(NetId id)
        {
            if (id.id == 0) return;

            lock (s_Lock)
            {
                s_FreeUseables.Enqueue(id);
            }
        }

        /// <summary>
        /// Resets the pool on plugin unload.
        /// </summary>
        public static void Clear()
        {
            lock (s_Lock)
            {
                s_FreeBlocks.Clear();
                s_FreeUseables.Clear();
            }
        }
    }
}

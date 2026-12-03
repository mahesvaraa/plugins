using System;
using UnityEngine;

namespace ArenaZone.Services
{
    public enum ArenaPhase
    {
        Idle,
        Shrinking,
        Staying
    }

    public interface IArenaService
    {
        bool IsActive { get; }
        Vector3 Center { get; }
        float CurrentRadius { get; }
        float TargetRadius { get; }
        ArenaPhase Phase { get; }

        void StartArena(Vector3 center, float initialRadius, float targetRadius, float shrinkDuration, float stayDuration);
        void StopArena();
    }
}

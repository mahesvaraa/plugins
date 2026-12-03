using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IArrestService
    {
        void Arrest(UnturnedPlayer arrester, UnturnedPlayer victim);
        void Release(UnturnedPlayer victim);
        bool IsArrested(string victimId);
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class ArrestService : IArrestService, IDisposable
    {
        private readonly ILogger<ArrestService> m_Logger;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly Dictionary<string, string> m_ArrestedPlayers = new(); // victimId -> arresterId
        private bool m_IsRunning;

        public ArrestService(ILogger<ArrestService> logger, IUnturnedUserDirectory unturnedUserDirectory)
        {
            m_Logger = logger;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_IsRunning = true;
            UniTask.Void(ArrestLoop);
        }

        public void Arrest(UnturnedPlayer arrester, UnturnedPlayer victim)
        {
            var victimId = victim.SteamId.ToString();
            var arresterId = arrester.SteamId.ToString();

            m_ArrestedPlayers[victimId] = arresterId;

            // Apply handcuffs in Unturned
            victim.Player.animator.captorID = arrester.SteamId;
            victim.Player.animator.captorItem = 0; 
            victim.Player.animator.sendGesture(EPlayerGesture.ARREST_START, true);
        }

        public void Release(UnturnedPlayer victim)
        {
            var victimId = victim.SteamId.ToString();
            m_ArrestedPlayers.Remove(victimId);

            // Release handcuffs in Unturned
            victim.Player.animator.captorID = Steamworks.CSteamID.Nil;
            victim.Player.animator.sendGesture(EPlayerGesture.ARREST_STOP, true);
        }

        public bool IsArrested(string victimId)
        {
            return m_ArrestedPlayers.ContainsKey(victimId);
        }

        private async UniTaskVoid ArrestLoop()
        {
            while (m_IsRunning)
            {
                await UniTask.Delay(500); // Check every 500ms

                if (m_ArrestedPlayers.Count == 0) continue;

                await UniTask.SwitchToMainThread();

                var toRemove = new List<string>();

                foreach (var pair in m_ArrestedPlayers)
                {
                    var victimUser = m_UnturnedUserDirectory.FindUser(pair.Key, OpenMod.API.Users.UserSearchMode.FindById) as UnturnedUser;
                    var arresterUser = m_UnturnedUserDirectory.FindUser(pair.Value, OpenMod.API.Users.UserSearchMode.FindById) as UnturnedUser;

                    if (victimUser?.Player?.Player?.channel?.owner == null || arresterUser?.Player?.Player?.channel?.owner == null)
                    {
                        toRemove.Add(pair.Key);
                        continue;
                    }

                    var victim = victimUser.Player;
                    var arrester = arresterUser.Player;

                    // Check distance
                    float dist = Vector3.Distance(victim.Player.transform.position, arrester.Player.transform.position);
                    if (dist > 3f) // If too far, pull the victim towards arrester
                    {
                        Vector3 targetPos = arrester.Player.transform.position + (victim.Player.transform.position - arrester.Player.transform.position).normalized * 2f;
                        victim.Player.teleportToLocation(targetPos, arrester.Player.transform.rotation.eulerAngles.y);
                    }
                }

                foreach (var id in toRemove)
                {
                    m_ArrestedPlayers.Remove(id);
                }
            }
        }

        public void Dispose()
        {
            m_IsRunning = false;
        }
    }
}

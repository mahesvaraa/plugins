#nullable enable
using OpenMod.Unturned.Players;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.Player.Components
{
    public class FrozenPlayerComponent : MonoBehaviour
    {
        private UnturnedPlayer? m_Player;

        public void Initialize(UnturnedPlayer player)
        {
            m_Player = player;
            m_Player.Player.movement.sendPluginSpeedMultiplier(0);
        }

        private void OnDestroy()
        {
            if (m_Player?.Player != null)
            {
                m_Player.Player.movement.sendPluginSpeedMultiplier(1);
            }
        }
    }
}
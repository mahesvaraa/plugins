using SDG.Unturned;
using UnityEngine;
using SDG.NetTransport;

namespace ArmorPlates
{
    public class ArmorPlatesComponent : MonoBehaviour
    {
        public int CurrentArmor { get; set; } = 0;
        public Player Player { get; private set; }

        private static readonly System.Reflection.FieldInfo StaminaField = typeof(PlayerLife).GetField("_stamina", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly System.Reflection.FieldInfo OxygenField = typeof(PlayerLife).GetField("_oxygen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly SDG.Unturned.ClientInstanceMethod<short> SendModifyStaminaMethod = typeof(PlayerLife).GetField("SendModifyStamina", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as SDG.Unturned.ClientInstanceMethod<short>;
        private static readonly SDG.Unturned.ClientInstanceMethod<byte, byte, byte, byte, byte, bool, bool> SendLifeStatsMethod = typeof(PlayerLife).GetField("SendLifeStats", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as SDG.Unturned.ClientInstanceMethod<byte, byte, byte, byte, byte, bool, bool>;

        private int _lastSentArmor = -1;
        private float _lastSyncTime = 0f;

        public void Init(Player player)
        {
            Player = player;
        }

        public void SetArmor(int value)
        {
            CurrentArmor = Mathf.Clamp(value, 0, 100);
            SyncStats(true);
        }

        public void SyncStats(bool force = false)
        {
            if (Player == null || Player.life == null) return;

            var config = ArmorPlatesPlugin.Instance.Configuration;
            bool useOxygen = config?.UseOxygenForArmor ?? true;

            // On server, keep stamina at 100 to allow jumping/sprinting
            StaminaField.SetValue(Player.life, (byte)100);
            
            if (useOxygen)
            {
                // Set oxygen to armor value on server
                OxygenField.SetValue(Player.life, (byte)CurrentArmor);
            }

            // Rate limit syncs unless forced
            // If armor changed, sync more often. If not, sync based on config to keep client UI in check.
            float syncInterval = (_lastSentArmor == CurrentArmor) ? (float)(config?.SyncInterval ?? 0.1) : 0.1f;
            if (!force && Time.time - _lastSyncTime < syncInterval) return;

            // 1. Keep client stamina at 100% to avoid movement blockage
            // We use a delta of 100 to ensure it stays at max on client
            if (SendModifyStaminaMethod != null)
            {
                SendModifyStaminaMethod.Invoke(Player.life.GetNetId(), ENetReliability.Reliable, Player.channel.GetOwnerTransportConnection(), (short)100);
            }

            // 2. Sync oxygen or stamina as armor value
            if (useOxygen)
            {
                // Sync oxygen as armor value. Since there's no SendModifyOxygen, 
                // we use SendLifeStats which is the standard way to sync oxygen.
                if (SendLifeStatsMethod != null)
                {
                    SendLifeStatsMethod.Invoke(
                        Player.life.GetNetId(), 
                        ENetReliability.Reliable, 
                        Player.channel.GetOwnerTransportConnection(),
                        Player.life.health,
                        Player.life.food,
                        Player.life.water,
                        Player.life.virus,
                        (byte)Mathf.Max(1, CurrentArmor),
                        Player.life.isBleeding,
                        Player.life.isBroken
                    );
                }
            }
            else
            {
                // Old behavior: sync stamina as armor
                if (SendModifyStaminaMethod != null)
                {
                    short delta = (short)(CurrentArmor - 100);
                    SendModifyStaminaMethod.Invoke(Player.life.GetNetId(), ENetReliability.Reliable, Player.channel.GetOwnerTransportConnection(), delta);
                }
            }

            _lastSentArmor = CurrentArmor;
            _lastSyncTime = Time.time;
        }
    }
}

using SDG.Unturned;
using UnityEngine;
using OpenMod.Unturned.Players;
using Microsoft.Extensions.Localization;
using Cysharp.Threading.Tasks;

namespace WoundedState
{
    public class WoundedPlayerComponent : MonoBehaviour
    {
        public UnturnedPlayer Player { get; private set; }
        public WoundedStateConfiguration Configuration { get; private set; }
        public IStringLocalizer<WoundedStatePlugin> Localizer { get; private set; }

        private float _lastBloodTrailTime;
        private float _lastAmbientSoundTime;
        private float _lastSelfReviveCheckTime;
        private float _accumulatedHealthLoss;
        private bool _isDestroying;

        public void Initialize(UnturnedPlayer player, WoundedStateConfiguration configuration, IStringLocalizer<WoundedStatePlugin> localizer)
        {
            Player = player;
            Configuration = configuration;
            Localizer = localizer;

            // Heal to 100% as per requirements
            Player.Player.life.askHeal(100, true, true);
            
            // Unequip items
            Player.Player.equipment.dequip();
            
            // Slow down
            Player.Player.movement.sendPluginSpeedMultiplier(Configuration.SpeedMultiplier);
            
            // Force prone
            Player.Player.stance.checkStance(EPlayerStance.PRONE, true);
            
            // Sound effect
            EffectManager.sendEffect(Configuration.DownedSoundEffectId, 16, Player.Player.transform.position);
            
            // Message
            UniTask.RunOnThreadPool(async () => {
                await Player.PrintMessageAsync(Localizer["DOWNED"]);
            }).Forget();
        }

        private void Update()
        {
            if (Player == null || Player.Player.life.isDead)
            {
                Destroy(this);
                return;
            }

            // Enforce PRONE stance
            if (Player.Player.stance.stance != EPlayerStance.PRONE)
            {
                Player.Player.stance.checkStance(EPlayerStance.PRONE, true);
            }
            
            // Prevent equipping items
            if (Player.Player.equipment.IsEquipAnimationFinished && Player.Player.equipment.isEquipped)
            {
                Player.Player.equipment.dequip();
            }

            // Health drain: 5% per second by default
            _accumulatedHealthLoss += Configuration.HealthLossRate * Time.deltaTime;
            
            if (_accumulatedHealthLoss >= 1.0f)
            {
                byte damageToApply = (byte)Mathf.FloorToInt(_accumulatedHealthLoss);
                _accumulatedHealthLoss -= damageToApply;

                // We use BLEEDING cause to avoid death messages that don't fit
                Player.Player.life.askDamage(damageToApply, Vector3.up, EDeathCause.BLEEDING, ELimb.SPINE, Player.Player.channel.owner.playerID.steamID, out _);
            }

            // Blood trail
            if (Time.time - _lastBloodTrailTime > Configuration.BloodTrailIntervalSeconds)
            {
                _lastBloodTrailTime = Time.time;
                SpawnBloodEffect();
            }
            
            // Ambient sound
            if (Time.time - _lastAmbientSoundTime > 10.0f) 
            {
                _lastAmbientSoundTime = Time.time;
                EffectManager.sendEffect(Configuration.DownedAmbientSoundEffectId, 16, Player.Player.transform.position);
            }

            // Self-revive check
            if (Time.time - _lastSelfReviveCheckTime > Configuration.SelfReviveCheckIntervalSeconds)
            {
                _lastSelfReviveCheckTime = Time.time;
                if (Random.value < Configuration.SelfReviveChance)
                {
                    FinishRescue(true);
                }
                else
                {
                    UniTask.RunOnThreadPool(async () => {
                        await Player.PrintMessageAsync(Localizer["SELF_REVIVE_FAILED"]);
                    }).Forget();
                }
            }
        }

        private void SpawnBloodEffect()
        {
            // Направленный урон в пол для создания лужи крови (как просил пользователь)
            RaycastHit hit;
            if (Physics.Raycast(Player.Player.transform.position + Vector3.up, Vector3.down, out hit, 2.0f, RayMasks.BLOCK_LEAN))
            {
                // Используем DamageTool.impact для создания визуального эффекта крови на поверхности.
                // EPhysicsMaterial.FLESH_DYNAMIC заставляет игру думать, что попали в плоть, создавая брызги крови.
                // Это "направленное нанесение внешнего урона" без самого урона игроку.
                DamageTool.impact(hit.point, hit.normal, EPhysicsMaterial.FLESH_DYNAMIC, true, Player.Player.channel.owner.playerID.steamID, hit.point);
            }
            else
            {
                // Fallback if no ground found
                EffectManager.sendEffect(Configuration.BloodEffectId, 16, Player.Player.transform.position);
            }
        }

        public void FinishRescue(bool selfRevive = false)
        {
            if (_isDestroying) return;
            _isDestroying = true;

            // Reset speed multiplier before destroying component to be sure
            Player.Player.movement.sendPluginSpeedMultiplier(1.0f);

            // Heal on rescue (20% as requested)
            Player.Player.life.askHeal(20, true, true);

            EffectManager.sendEffect(Configuration.RevivedSoundEffectId, 16, Player.Player.transform.position);
            
            UniTask.RunOnThreadPool(async () => {
                if (selfRevive)
                {
                    await Player.PrintMessageAsync(Localizer["SELF_REVIVE_SUCCESS"]);
                }
                else
                {
                    await Player.PrintMessageAsync(Localizer["REVIVED"]);
                }
            }).Forget();

            Destroy(this);
        }

        private void OnDestroy()
        {
            if (Player != null && Player.Player != null)
            {
                // Ensure speed is reset on the main thread
                var player = Player.Player;
                player.movement.sendPluginSpeedMultiplier(1.0f);
            }
        }
    }
}

using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;

namespace GrenadierZombies
{
    [Command("zanim")]
    [CommandDescription("Plays test animations, transforms scale/type, or changes locomotion on the nearest zombie")]
    [CommandSyntax("<animation|speciality|locomotion>")]
    public class CommandZAnim : UnturnedCommand
    {
        public CommandZAnim(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Length < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var user = Context.Actor as UnturnedUser;
            if (user == null || user.Player == null)
            {
                await PrintAsync("This command can only be used by players in-game!");
                return;
            }

            string rawAction = Context.Parameters[0];
            string action = rawAction.ToLowerInvariant().Replace("-", "_");
            Player player = user.Player.Player;
            Vector3 eyePos = player.transform.position + Vector3.up * player.look.eyes;
            Vector3 lookDir = player.look.aim.forward;

            Zombie targetZombie = null;
            float closestDistance = 35.0f;

            // 1. Raycast towards crosshair
            if (Physics.Raycast(eyePos, lookDir, out RaycastHit hit, 35.0f, RayMasks.ENEMY))
            {
                targetZombie = hit.collider.GetComponentInParent<Zombie>();
            }

            // 2. Fallback to closest living zombie within range
            if (targetZombie == null)
            {
                if (LevelNavigation.tryGetBounds(player.transform.position, out byte bound))
                {
                    var region = ZombieManager.regions[bound];
                    foreach (var z in region.zombies)
                    {
                        if (z == null || z.isDead) continue;
                        float d = Vector3.Distance(player.transform.position, z.transform.position);
                        if (d < closestDistance)
                        {
                            closestDistance = d;
                            targetZombie = z;
                        }
                    }
                }
            }

            if (targetZombie == null)
            {
                await PrintAsync("<color=yellow>[ZAnim]</color> No living zombies found within 35 meters!");
                return;
            }

            // Subcommand: /zanim move <0-5>
            if (action == "move" && Context.Parameters.Length >= 2)
            {
                if (byte.TryParse(Context.Parameters[1], out byte moveVal) && moveVal <= 5)
                {
                    targetZombie.move = moveVal;
                    ResyncZombieAlive(targetZombie);
                    await PrintAsync($"<color=green>[ZAnim]</color> Zombie ID {targetZombie.id} walking style set to Move_{moveVal}!");
                    return;
                }
                await PrintAsync("<color=red>[ZAnim]</color> Usage: /zanim move <0-5>");
                return;
            }

            // Subcommand: /zanim idle <0-4>
            if (action == "idle" && Context.Parameters.Length >= 2)
            {
                if (byte.TryParse(Context.Parameters[1], out byte idleVal) && idleVal <= 4)
                {
                    targetZombie.idle = idleVal;
                    ResyncZombieAlive(targetZombie);
                    await PrintAsync($"<color=green>[ZAnim]</color> Zombie ID {targetZombie.id} idle stance set to Idle_{idleVal}!");
                    return;
                }
                await PrintAsync("<color=red>[ZAnim]</color> Usage: /zanim idle <0-4>");
                return;
            }

            // Combined sprint specials:
            if (action == "ghostsprint" || action == "ghostsprinter")
            {
                targetZombie.move = 5;
                targetZombie.idle = 4;
                ZombieManager.sendZombieSpeciality(targetZombie, EZombieSpeciality.FLANKER_STALK);
                ResyncZombieAlive(targetZombie);
                await PrintAsync($"<color=green>[ZAnim]</color> Zombie ID {targetZombie.id} is now a GHOST SPRINTER (semi-transparent on all fours)!");
                return;
            }

            if (action == "spiritsprint")
            {
                targetZombie.move = 5;
                targetZombie.idle = 4;
                ZombieManager.sendZombieSpeciality(targetZombie, EZombieSpeciality.SPIRIT);
                ResyncZombieAlive(targetZombie);
                await PrintAsync($"<color=green>[ZAnim]</color> Zombie ID {targetZombie.id} is now a SPIRIT SPRINTER (purple glowing ghost on all fours)!");
                return;
            }

            if (action == "megasprint")
            {
                targetZombie.move = 5;
                targetZombie.idle = 4;
                ZombieManager.sendZombieSpeciality(targetZombie, EZombieSpeciality.MEGA);
                ResyncZombieAlive(targetZombie);
                await PrintAsync($"<color=green>[ZAnim]</color> Zombie ID {targetZombie.id} is now a GIANT MEGA ZOMBIE SPRINTING ON ALL FOURS!");
                return;
            }

            // Check if action matches one of the Action Animations:
            if (PlayAnimation(targetZombie, action))
            {
                await PrintAsync($"<color=green>[ZAnim]</color> Played animation '{action}' on zombie ID {targetZombie.id} (Speciality: {targetZombie.speciality})!");
                return;
            }

            // Try resolving to any EZombieSpeciality (Full 24 types + friendly aliases):
            if (TryResolveSpeciality(action, out EZombieSpeciality resolvedSpec))
            {
                ZombieManager.sendZombieSpeciality(targetZombie, resolvedSpec);
                ResyncZombieAlive(targetZombie);
                await PrintAsync($"<color=green>[ZAnim]</color> Zombie ID {targetZombie.id} transformed into <color=yellow>{resolvedSpec}</color>!");
                return;
            }

            await PrintAsync($"<color=red>[ZAnim]</color> Unknown command '{rawAction}'. Check /zanim for animations, specialities, and locomotion styles.");
        }

        private static bool TryResolveSpeciality(string alias, out EZombieSpeciality result)
        {
            // Exact Enum match first
            if (Enum.TryParse(alias, true, out result))
            {
                return true;
            }

            // Prefix "boss_" if user typed short name
            if (Enum.TryParse("BOSS_" + alias, true, out result))
            {
                return true;
            }

            // Prefix "dl_" if user typed volatile
            if (Enum.TryParse("DL_" + alias, true, out result))
            {
                return true;
            }

            // Friendly aliases for all Unturned zombie specialities:
            switch (alias)
            {
                // Standard:
                case "normal":
                case "walker":
                case "small":
                case "mini":
                    result = EZombieSpeciality.NORMAL;
                    return true;
                case "mega":
                case "giant":
                case "big":
                    result = EZombieSpeciality.MEGA;
                    return true;
                case "crawler":
                case "crawl":
                    result = EZombieSpeciality.CRAWLER;
                    return true;
                case "sprinter":
                case "sprint":
                    result = EZombieSpeciality.SPRINTER;
                    return true;
                case "flanker":
                case "stalk":
                case "ghost":
                    result = EZombieSpeciality.FLANKER_STALK;
                    return true;
                case "flanker_friendly":
                case "friendly":
                    result = EZombieSpeciality.FLANKER_FRIENDLY;
                    return true;
                case "burner":
                case "fire":
                    result = EZombieSpeciality.BURNER;
                    return true;
                case "acid":
                case "spitter":
                    result = EZombieSpeciality.ACID;
                    return true;
                case "spirit":
                    result = EZombieSpeciality.SPIRIT;
                    return true;

                // Bosses:
                case "electric":
                case "spark":
                case "lightning":
                case "megaelectric":
                    result = EZombieSpeciality.BOSS_ELECTRIC;
                    return true;
                case "wind":
                case "stomp":
                case "megawind":
                    result = EZombieSpeciality.BOSS_WIND;
                    return true;
                case "bossfire":
                case "megafire":
                    result = EZombieSpeciality.BOSS_FIRE;
                    return true;
                case "magma":
                case "megamagma":
                case "lava":
                    result = EZombieSpeciality.BOSS_MAGMA;
                    return true;
                case "all":
                case "boss_all":
                case "megaall":
                    result = EZombieSpeciality.BOSS_ALL;
                    return true;
                case "megaspirit":
                case "boss_spirit":
                    result = EZombieSpeciality.BOSS_SPIRIT;
                    return true;
                case "nuclear":
                case "nuke":
                case "radioactive":
                case "boss_nuclear":
                    result = EZombieSpeciality.BOSS_NUCLEAR;
                    return true;

                // Crossover & Map Bosses:
                case "red_volatile":
                case "volatile_red":
                case "volatile":
                    result = EZombieSpeciality.DL_RED_VOLATILE;
                    return true;
                case "blue_volatile":
                case "volatile_blue":
                    result = EZombieSpeciality.DL_BLUE_VOLATILE;
                    return true;
                case "elver":
                case "elver_stomper":
                case "boss_elver":
                    result = EZombieSpeciality.BOSS_ELVER_STOMPER;
                    return true;
                case "kuwait":
                case "boss_kuwait":
                    result = EZombieSpeciality.BOSS_KUWAIT;
                    return true;
                case "buak_electric":
                    result = EZombieSpeciality.BOSS_BUAK_ELECTRIC;
                    return true;
                case "buak_wind":
                    result = EZombieSpeciality.BOSS_BUAK_WIND;
                    return true;
                case "buak_fire":
                    result = EZombieSpeciality.BOSS_BUAK_FIRE;
                    return true;
                case "buak":
                case "buak_final":
                case "boss_buak_final":
                    result = EZombieSpeciality.BOSS_BUAK_FINAL;
                    return true;
                default:
                    result = EZombieSpeciality.NONE;
                    return false;
            }
        }

        private static void ResyncZombieAlive(Zombie zombie)
        {
            if (zombie == null || zombie.isDead) return;
            byte angle = (byte)Mathf.RoundToInt(zombie.transform.rotation.eulerAngles.y / 2f);
            ZombieManager.sendZombieAlive(
                zombie,
                zombie.type,
                (byte)zombie.speciality,
                zombie.shirt,
                zombie.pants,
                zombie.hat,
                zombie.gear,
                zombie.transform.position,
                angle);
        }

        public static bool PlayAnimation(Zombie zombie, string anim)
        {
            if (zombie == null || zombie.isDead) return false;

            switch (anim.ToLowerInvariant())
            {
                case "boulder":
                case "throw":
                    ZombieManager.sendZombieThrow(zombie);
                    return true;
                case "spit":
                    ZombieManager.sendZombieSpit(zombie);
                    return true;
                case "stomp":
                    ZombieManager.sendZombieStomp(zombie);
                    return true;
                case "breath":
                    EZombieSpeciality oldSpec = zombie.speciality;
                    ZombieManager.sendZombieSpeciality(zombie, EZombieSpeciality.BOSS_FIRE);
                    ZombieManager.sendZombieBreath(zombie);
                    ResetSpecialityAfter(zombie, oldSpec, 2200).Forget();
                    return true;
                case "charge":
                    ZombieManager.sendZombieCharge(zombie);
                    return true;
                case "stun":
                    ZombieManager.sendZombieStun(zombie, 0);
                    return true;
                case "attack":
                    ZombieManager.sendZombieAttack(zombie, 0);
                    return true;
                case "startle":
                    ZombieManager.sendZombieStartle(zombie, 0);
                    return true;
                default:
                    return false;
            }
        }

        private static async UniTaskVoid ResetSpecialityAfter(Zombie zombie, EZombieSpeciality oldSpec, int delayMs)
        {
            await UniTask.Delay(TimeSpan.FromMilliseconds(delayMs));
            await UniTask.SwitchToMainThread();
            if (zombie != null && !zombie.isDead)
            {
                ZombieManager.sendZombieSpeciality(zombie, oldSpec);
            }
        }
    }
}

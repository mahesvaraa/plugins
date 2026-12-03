using System;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedMasterControl.Models;
using UnturnedMasterControl.Services;
using UnityEngine;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IZombieService
    {
        void ApplySettings();
        void ApplyToZombie(Zombie zombie);
    }

    public class ZombieService : IZombieService
    {
        private readonly IConfigService _configService;

        public ZombieService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<ZombieSettings>("Zombie");
            
            var config = Provider.modeConfigData.Zombies;
            config.Damage_Multiplier = settings.DamageMultiplier;
            config.Respawn_Day_Time = settings.RespawnDayTime;
            config.Respawn_Night_Time = settings.RespawnNightTime;
            config.Spawn_Chance = settings.SpawnChance;
            config.Min_Drops = settings.MinDrops;
            config.Max_Drops = settings.MaxDrops;
            config.Can_Target_Barricades = settings.CanTargetBarricades;
            config.Can_Target_Structures = settings.CanTargetStructures;
            config.Can_Target_Vehicles = settings.CanTargetVehicles;
        }

        public void ApplyToZombie(Zombie zombie)
        {
            var settings = _configService.GetConfig<ZombieSettings>("Zombie");
            
            // Adjust health based on multipliers
            float multiplier = settings.HealthMultiplier;
            switch (zombie.speciality)
            {
                case EZombieSpeciality.NORMAL: multiplier *= settings.Normal.HealthMultiplier; break;
                case EZombieSpeciality.MEGA: multiplier *= settings.Mega.HealthMultiplier; break;
                case EZombieSpeciality.CRAWLER: multiplier *= settings.Crawler.HealthMultiplier; break;
                case EZombieSpeciality.SPRINTER: multiplier *= settings.Sprinter.HealthMultiplier; break;
            }
            
            zombie.maxHealth = (ushort)(zombie.maxHealth * multiplier);
            zombie.health = zombie.maxHealth;

            // Apply speed multiplier to the seeker component
            var seeker = zombie.GetComponent("LegacyAIPath");
            if (seeker != null)
            {
                var type = seeker.GetType();
                var speedField = type.GetField("speed") ?? type.GetProperty("speed") as System.Reflection.MemberInfo;
                if (speedField is System.Reflection.FieldInfo fi)
                {
                    fi.SetValue(seeker, settings.SpeedMultiplier * zombie.speciality switch
                    {
                        EZombieSpeciality.SPRINTER => 5.5f,
                        EZombieSpeciality.MEGA => 4.5f,
                        EZombieSpeciality.CRAWLER => 1.5f,
                        _ => 3.5f
                    });
                }
                else if (speedField is System.Reflection.PropertyInfo pi)
                {
                    pi.SetValue(seeker, settings.SpeedMultiplier * zombie.speciality switch
                    {
                        EZombieSpeciality.SPRINTER => 5.5f,
                        EZombieSpeciality.MEGA => 4.5f,
                        EZombieSpeciality.CRAWLER => 1.5f,
                        _ => 3.5f
                    });
                }
            }
        }
    }
}

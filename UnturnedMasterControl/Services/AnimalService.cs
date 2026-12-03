using System;
using System.Collections.Generic;
using System.Reflection;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedMasterControl.Models;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IAnimalService
    {
        void ApplySettings();
        void ApplyToAnimal(Animal animal);
    }

    public class AnimalService : IAnimalService
    {
        private readonly IConfigService _configService;
        
        private static readonly FieldInfo HealthField = typeof(AnimalAsset).GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo DamageField = typeof(AnimalAsset).GetField("_damage", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SpeedRunField = typeof(AnimalAsset).GetField("_speedRun", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SpeedWalkField = typeof(AnimalAsset).GetField("_speedWalk", BindingFlags.Instance | BindingFlags.NonPublic);

        public AnimalService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<AnimalSettings>("Animal");
            
            var animalAssets = new List<AnimalAsset>();
            Assets.find<AnimalAsset>(animalAssets);

            foreach (var asset in animalAssets)
            {
                if (HealthField != null)
                {
                    ushort baseHealth = (ushort)HealthField.GetValue(asset);
                    HealthField.SetValue(asset, (ushort)(baseHealth * settings.HealthMultiplier));
                }

                if (DamageField != null)
                {
                    byte baseDamage = (byte)DamageField.GetValue(asset);
                    DamageField.SetValue(asset, (byte)(baseDamage * settings.DamageMultiplier));
                }

                if (SpeedRunField != null)
                {
                    float baseSpeed = (float)SpeedRunField.GetValue(asset);
                    SpeedRunField.SetValue(asset, baseSpeed * settings.SpeedMultiplier);
                }

                if (SpeedWalkField != null)
                {
                    float baseSpeed = (float)SpeedWalkField.GetValue(asset);
                    SpeedWalkField.SetValue(asset, baseSpeed * settings.SpeedMultiplier);
                }
            }

            // Apply to existing animals
            foreach (var animal in AnimalManager.animals)
            {
                ApplyToAnimal(animal);
            }
        }

        public void ApplyToAnimal(Animal animal)
        {
            var settings = _configService.GetConfig<AnimalSettings>("Animal");
            // Animal class has its own health, but it's initialized from asset
            // If we want to change existing animals, we might need to update their current health
        }
    }
}

using System;
using System.Collections.Generic;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace VendingMachineShop
{
    public static class VendingPowerService
    {
        private static readonly HashSet<Transform> s_SpawnedGenerators = new();

        public static void Initialize()
        {
            BarricadeDrop.OnSalvageRequested_Global += OnSalvageRequested;
            Level.onLevelLoaded += OnLevelLoaded;

            if (Level.isLoaded)
            {
                PowerVendingMachines();
            }
        }

        public static void Unload()
        {
            BarricadeDrop.OnSalvageRequested_Global -= OnSalvageRequested;
            Level.onLevelLoaded -= OnLevelLoaded;
            s_SpawnedGenerators.Clear();
        }

        private static void OnLevelLoaded(int level)
        {
            PowerVendingMachines();
        }

        public static void PowerVendingMachines()
        {
            try
            {
                var config = VendingMachineShopPlugin.Instance?.PluginConfig?.Vending;
                if (config != null && !config.AutoPowerMachines)
                {
                    return;
                }

                if (LevelObjects.objects == null)
                {
                    return;
                }

                ItemBarricadeAsset genAsset = Assets.find(EAssetType.ITEM, 458) as ItemBarricadeAsset // Генератор промышленный
                                           ?? Assets.find(EAssetType.ITEM, 66) as ItemBarricadeAsset; // Портативный

                if (genAsset == null)
                {
                    UnturnedLog.warn("[VendingMachineShop] Generator asset not found, unable to auto-power vending machines.");
                    return;
                }

                int poweredCount = 0;

                for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                {
                    for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                    {
                        var regionList = LevelObjects.objects[x, y];
                        if (regionList == null) continue;

                        for (int i = 0; i < regionList.Count; i++)
                        {
                            var obj = regionList[i];
                            if (obj == null || obj.transform == null) continue;

                            if (obj.interactable is InteractableObjectDropper dropper)
                            {
                                Vector3 pos = dropper.transform.position;
                                // Проверяем, есть ли уже электропитание в точке автомата
                                if (InteractableGenerator.IsWorldPositionPowered(pos))
                                {
                                    continue;
                                }

                                // Размещаем скрытый генератор со смещением по высоте из конфигурации
                                float yOffset = config?.GeneratorYOffset ?? -1.2f;
                                Vector3 spawnPos = pos + new Vector3(0f, yOffset, 0f);

                                byte[] state = new byte[3];
                                state[0] = 1; // Включен
                                BitConverter.GetBytes((ushort)10000).CopyTo(state, 1); // Полный бак

                                Barricade barricade = new Barricade(genAsset, genAsset.health, state);
                                Transform genTransform = BarricadeManager.dropBarricade(barricade, null, spawnPos, 0f, 0f, 0f, 0uL, 0uL);

                                if (genTransform != null)
                                {
                                    s_SpawnedGenerators.Add(genTransform);
                                    var gen = genTransform.GetComponent<InteractableGenerator>();
                                    if (gen != null)
                                    {
                                        gen.tellFuel(10000);
                                        gen.updatePowered(true);
                                    }
                                    poweredCount++;
                                }
                            }
                        }
                    }
                }

                if (poweredCount > 0)
                {
                    UnturnedLog.info($"[VendingMachineShop] Powered {poweredCount} vending machines with hidden generators.");
                }
            }
            catch (Exception ex)
            {
                UnturnedLog.exception(ex, "[VendingMachineShop] Error while powering vending machines:");
            }
        }

        // Запрещаем игрокам демонтировать служебные генераторы
        private static void OnSalvageRequested(BarricadeDrop drop, SteamPlayer requester, ref bool shouldAllow)
        {
            if (drop?.model != null && s_SpawnedGenerators.Contains(drop.model))
            {
                shouldAllow = false;
            }
        }
    }
}

using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using SDG.Unturned;
using UnityEngine;

namespace uEssentials_OpenMod.Commands
{
    [Command("autofill")]
    [CommandDescription("Automatically fills door and window openings in buildings across the map")]
    [CommandSyntax("<metal|maple|birch|pine> [glass|shutter]")]
    public class CommandAutoFill : UnturnedCommand
    {
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandAutoFill(IStringLocalizer stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            string material = Context.Parameters[0].ToLower();
            string windowType = Context.Parameters.Count > 1 ? Context.Parameters[1].ToLower() : "shutter";

            ushort doorId;
            ushort gateId;
            ushort shutterId;
            ushort hatchId;
            ushort glassId;

            switch (material)
            {
                case "metal":
                    doorId = 378;
                    gateId = 457;
                    shutterId = 1226;
                    hatchId = 454;
                    glassId = 1298; // Bulletproof
                    break;
                case "maple":
                case "wood":
                    doorId = 281;
                    gateId = 451;
                    shutterId = 1223;
                    hatchId = 452;
                    glassId = 1297;
                    break;
                case "birch":
                    doorId = 282;
                    gateId = 455;
                    shutterId = 1224;
                    hatchId = 453;
                    glassId = 1297;
                    break;
                case "pine":
                    doorId = 283;
                    gateId = 456;
                    shutterId = 1225;
                    hatchId = 454;
                    glassId = 1297;
                    break;
                default:
                    throw new CommandWrongUsageException($"Unknown material: {material}. Use metal, maple, birch, or pine.");
            }

            ushort windowId = (windowType == "glass") ? glassId : shutterId;

            var doorAsset = Assets.find(EAssetType.ITEM, doorId) as ItemBarricadeAsset;
            var windowAsset = Assets.find(EAssetType.ITEM, windowId) as ItemBarricadeAsset;
            var gateAsset = Assets.find(EAssetType.ITEM, gateId) as ItemBarricadeAsset;
            var shutterAsset = Assets.find(EAssetType.ITEM, shutterId) as ItemBarricadeAsset;
            var hatchAsset = Assets.find(EAssetType.ITEM, hatchId) as ItemBarricadeAsset;

            if (doorAsset == null) throw new Exception($"Door asset {doorId} not found.");
            if (windowAsset == null) throw new Exception($"Window asset {windowId} not found.");

            int filledCount = 0;
            int skippedCount = 0;

            await UniTask.SwitchToMainThread();

            for (byte x = 0; x < Regions.WORLD_SIZE; x++)
            {
                for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                {
                    var regionObjects = LevelObjects.objects[x, y];
                    foreach (var levelObject in regionObjects)
                    {
                        if (levelObject == null || levelObject.asset == null || levelObject.transform == null)
                            continue;

                        var asset = levelObject.asset;
                        if (asset.slotsGameObject == null)
                            continue;

                        GameObject slotsPrefab = asset.slotsGameObject.getOrLoad();
                        if (slotsPrefab == null)
                            continue;

                        foreach (Transform slot in slotsPrefab.transform)
                        {
                            Vector3 worldPos = levelObject.transform.TransformPoint(slot.localPosition);
                            Quaternion worldRot = levelObject.transform.rotation * slot.localRotation;

                            // Determine which asset to use based on slot name
                            ItemBarricadeAsset targetAsset = null;
                            string slotName = slot.name.ToLower();

                            bool isWindow = slotName.Contains("window") || slotName.Contains("slot");
                            
                            if (slotName.Contains("door"))
                                targetAsset = doorAsset;
                            else if (isWindow)
                                targetAsset = windowAsset;
                            else if (slotName.Contains("gate"))
                                targetAsset = gateAsset;
                            else if (slotName.Contains("shutter"))
                                targetAsset = shutterAsset;
                            else if (slotName.Contains("hatch"))
                                targetAsset = hatchAsset;

                            if (targetAsset == null)
                                continue;

                            // Apply 90 degree offset as requested and account for building rotation
                            // We use the full rotation to support tilted buildings if necessary
                            Quaternion finalRot = worldRot * Quaternion.Euler(0, 90f, 0);
                            
                            float angle_x = finalRot.eulerAngles.x;
                            float angle_y = finalRot.eulerAngles.y;
                            float angle_z = finalRot.eulerAngles.z;

                            // Handle potential wide windows for both glass and shutter
                            float width = 1.0f;
                            BoxCollider box = slot.GetComponent<BoxCollider>();
                            if (box != null)
                            {
                                // Width is typically the larger horizontal dimension in local space
                                width = Mathf.Max(box.size.x * slot.localScale.x, box.size.z * slot.localScale.z);
                            }

                            int count = 1;
                            float step = 0;
                            
                            if (isWindow && width > 1.5f)
                            {
                                count = Mathf.CeilToInt(width / 1.0f);
                                if (count > 1)
                                {
                                    step = width / count;
                                }
                            }

                            Vector3 widthDir = worldRot * Vector3.right;

                            for (int i = 0; i < count; i++)
                            {
                                Vector3 pos = worldPos;
                                if (count > 1)
                                {
                                    float offset = (i + 0.5f) * step - (width * 0.5f);
                                    pos = worldPos + (widthDir * offset);
                                }

                                // Check if slot/sub-slot is already occupied
                                bool alreadyOccupied = false;
                                Collider[] colliders = Physics.OverlapSphere(pos, 0.25f, RayMasks.BARRICADE | RayMasks.STRUCTURE);
                                if (colliders.Length > 0)
                                {
                                    alreadyOccupied = true;
                                }

                                if (alreadyOccupied)
                                {
                                    skippedCount++;
                                    continue;
                                }

                                // Drop the barricade using the calculated rotation
                                BarricadeManager.dropBarricade(new Barricade(targetAsset), null, pos, angle_x, angle_y, angle_z, 0, 0);
                                filledCount++;
                            }
                        }
                    }
                }
                
                // Yield to prevent server lag
                if (x % 5 == 0)
                {
                    await UniTask.Yield();
                }
            }

            await UniTask.SwitchToThreadPool();
            await Context.Actor.PrintHintAsync($"Auto-fill complete ({material} {windowType})! Filled: {filledCount}, Skipped (occupied): {skippedCount}");
        }
    }
}

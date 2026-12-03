#nullable enable
using HarmonyLib;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using UnityEngine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Ioc;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Patches
{
    internal static class UEssentialsBuildingPatches
    {
        private static IConfiguration? s_Configuration;
        private static IStringLocalizer? s_StringLocalizer;

        public static void Initialize(IConfiguration configuration, IStringLocalizer stringLocalizer)
        {
            s_Configuration = configuration;
            s_StringLocalizer = stringLocalizer;

            BarricadeManager.onDeployBarricadeRequested -= OnDeployBarricadeRequested;
            BarricadeManager.onDeployBarricadeRequested += OnDeployBarricadeRequested;

            StructureManager.onDeployStructureRequested -= OnDeployStructureRequested;
            StructureManager.onDeployStructureRequested += OnDeployStructureRequested;
        }

        public static void Uninitialize()
        {
            BarricadeManager.onDeployBarricadeRequested -= OnDeployBarricadeRequested;
            StructureManager.onDeployStructureRequested -= OnDeployStructureRequested;
        }

        private static void OnDeployBarricadeRequested(Barricade barricade, ItemBarricadeAsset asset, Transform hit, ref Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            if (s_Configuration == null)
            {
                return;
            }

            var config = s_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return;

            if (!config.Allow_Barricades_Buildings)
            {
                SteamPlayer steamPlayer = PlayerTool.getSteamPlayer(new Steamworks.CSteamID(owner));
                if (steamPlayer != null && steamPlayer.player != null)
                {
                    Player player = steamPlayer.player;
                    RaycastHit hitRay;
                    if (Physics.Raycast(player.look.aim.position, player.look.aim.forward, out hitRay, 6, RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.SMALL))
                    {
                        shouldAllow = false;
                        if (config.BuildingRestrictions.SendBarricadeDeniedMessage && s_StringLocalizer != null)
                        {
                            var translatedMsg = s_StringLocalizer["BuildingRestrictions:BarricadeDeniedMessage"];
                            if (UEssentialsHints.HintService != null)
                            {
                                UEssentialsHints.HintService.SendHint(player, translatedMsg);
                            }
                            else
                            {
                                ChatManager.serverSendMessage(translatedMsg, Palette.COLOR_R, null, player.channel.owner, EChatMode.SAY, null, true);
                            }
                        }
                    }
                }
            }
        }

        private static void OnDeployStructureRequested(Structure structure, ItemStructureAsset asset, ref Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            if (s_Configuration == null)
            {
                return;
            }

            var config = s_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return;

            if (!config.Allow_Structures_Buildings)
            {
                SteamPlayer steamPlayer = PlayerTool.getSteamPlayer(new Steamworks.CSteamID(owner));
                if (steamPlayer != null && steamPlayer.player != null)
                {
                    Player player = steamPlayer.player;
                    RaycastHit hitRay;
                    if (Physics.Raycast(player.look.aim.position, player.look.aim.forward, out hitRay, 6, RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.SMALL))
                    {
                        shouldAllow = false;
                        if (config.BuildingRestrictions.SendStructureDeniedMessage && s_StringLocalizer != null)
                        {
                            var translatedMsg = s_StringLocalizer["BuildingRestrictions:StructureDeniedMessage"];
                            if (UEssentialsHints.HintService != null)
                            {
                                UEssentialsHints.HintService.SendHint(player, translatedMsg);
                            }
                            else
                            {
                                ChatManager.serverSendMessage(translatedMsg, Palette.COLOR_R, null, player.channel.owner, EChatMode.SAY, null, true);
                            }
                        }
                    }
                }
            }
        }
    }
}


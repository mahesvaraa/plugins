using System;
using System.Collections.Generic;
using SDG.Unturned;
using UnityEngine;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.UI
{
    public class MasterControlUI : MonoBehaviour
    {
        private static readonly short KEY = 23000;
        private static readonly Guid EFFECT_GUID = new Guid("8e7a6b5c-4d3e-2f1a-0b9c-8d7e6f5a4b3c"); // Dummy GUID

        public static void Open(Player player)
        {
            EffectAsset effectAsset = Assets.find<EffectAsset>(EFFECT_GUID);
            if (effectAsset != null)
            {
                EffectManager.sendUIEffect(effectAsset.id, KEY, player.channel.owner.transportConnection, true);
                player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            }
        }

        public static void Close(Player player)
        {
            EffectManager.askEffectClearByID((ushort)KEY, player.channel.owner.transportConnection);
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
        }
    }
}

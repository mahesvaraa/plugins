using SDG.Unturned;
using UnityEngine;
using System;

namespace DynamicNPC
{
    public class DynamicNPCDialogueTargetComponent : MonoBehaviour, IDialogueTarget
    {
        private Player m_NpcPlayer;
        private NPCConfig m_Config;
        private DialogueAsset m_DialogueAsset;

        public void Initialize(Player npcPlayer, NPCConfig config)
        {
            m_NpcPlayer = npcPlayer;
            m_Config = config;
            
            if (string.IsNullOrEmpty(config.DialogueGuid))
            {
                UnityEngine.Debug.LogWarning($"[DynamicNPC] NPC {config.Id} has no DialogueGuid or ID configured.");
                return;
            }

            // Try find by GUID first
            if (Guid.TryParse(config.DialogueGuid, out var guid))
            {
                m_DialogueAsset = Assets.find<DialogueAsset>(guid);
            }

            // If not found by GUID, try find by ID (ushort)
            if (m_DialogueAsset == null && ushort.TryParse(config.DialogueGuid, out var id))
            {
                m_DialogueAsset = Assets.find(EAssetType.NPC, id) as DialogueAsset;
            }

            if (m_DialogueAsset == null)
            {
                UnityEngine.Debug.LogError($"[DynamicNPC] Failed to find DialogueAsset for NPC {config.Id} using '{config.DialogueGuid}' (tried GUID and ID)");
            }
            else
            {
                UnityEngine.Debug.Log($"[DynamicNPC] Successfully linked DialogueAsset {m_DialogueAsset.name} (ID: {m_DialogueAsset.id}) to NPC {config.Id}");
            }
        }

        public Vector3 GetDialogueTargetWorldPosition()
        {
            return m_NpcPlayer.transform.position;
        }

        public NetId GetDialogueTargetNetId()
        {
            // Используем NetId трансформа игрока, так как именно его ищет клиент 
            // через InteractableObjectNPC.GetDialogueTargetFromNetId
            return NetIdRegistry.GetTransformNetId(m_NpcPlayer.transform);
        }

        public bool ShouldServerApproveDialogueRequest(Player withPlayer)
        {
            return m_DialogueAsset != null;
        }

        public DialogueAsset FindStartingDialogueAsset()
        {
            return m_DialogueAsset;
        }

        public string GetDialogueTargetDebugName()
        {
            return m_Config.CharacterName;
        }

        public string GetDialogueTargetNameShownToPlayer(Player player)
        {
            return m_Config.CharacterName;
        }

        public void SetFaceOverride(byte? faceOverride)
        {
            // Not implemented for dummy players easily without modifying clothes
        }

        public void SetIsTalkingWithLocalPlayer(bool isTalkingWithLocalPlayer)
        {
            // Could implement looking at player here
        }
    }
}

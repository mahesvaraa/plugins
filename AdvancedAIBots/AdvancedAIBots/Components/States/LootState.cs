using UnityEngine;
using Microsoft.Extensions.Logging;
using SDG.Unturned;
using System.Collections.Generic;

namespace AdvancedAIBots.Components.States
{
    public class LootState : IAIBotState
    {
        private InteractableItem m_TargetItem;
        private ItemRegion m_TargetRegion;
        private float m_SearchTimer = 0f;
        private float m_GiveUpTimer = 0f;

        public void Enter(AIBotComponent bot)
        {
            if (bot.Config.DebugLogging)
                bot.Logger.LogInformation($"[Bot {bot.Profile.Id}] Entering LootState");
                
            m_GiveUpTimer = Time.realtimeSinceStartup;
            FindItem(bot);
        }

        public void Update(AIBotComponent bot)
        {
            // Give up if taking too long (stuck)
            if (Time.realtimeSinceStartup - m_GiveUpTimer > 10f)
            {
                bot.ChangeState(new PatrolState());
                return;
            }

            // Target lost or picked up by someone else
            if (m_TargetItem == null || m_TargetItem.item == null || m_TargetRegion == null || !m_TargetRegion.drops.Exists(d => d.interactableItem == m_TargetItem))
            {
                FindItem(bot);
                
                if (m_TargetItem == null)
                {
                    bot.ChangeState(new PatrolState());
                    return;
                }
            }

            Vector3 itemPos = m_TargetItem.transform.position;
            float dist = Vector3.Distance(bot.transform.position, itemPos);

            if (dist > 1.5f)
            {
                bot.NavigateTo(itemPos);
            }
            else
            {
                bot.StopMovement();
                PickupItem(bot);
                bot.ChangeState(new PatrolState());
            }
        }

        public void Exit(AIBotComponent bot)
        {
        }

        private void FindItem(AIBotComponent bot)
        {
            m_TargetItem = null;
            m_TargetRegion = null;
            
            float closestDist = bot.Profile.ScavengeRadius * bot.Profile.ScavengeRadius;

            if (Regions.tryGetCoordinate(bot.transform.position, out byte x, out byte y))
            {
                for (int i = 0; i < ItemManager.regions.GetLength(0); i++)
                {
                    for (int j = 0; j < ItemManager.regions.GetLength(1); j++)
                    {
                        if (Mathf.Abs(x - i) <= 1 && Mathf.Abs(y - j) <= 1)
                        {
                            ItemRegion region = ItemManager.regions[i, j];
                            for (int k = 0; k < region.drops.Count; k++)
                            {
                                InteractableItem interactable = region.drops[k].interactableItem;
                                if (interactable != null)
                                {
                                    float sqrDist = (interactable.transform.position - bot.transform.position).sqrMagnitude;
                                    if (sqrDist < closestDist)
                                    {
                                        closestDist = sqrDist;
                                        m_TargetItem = interactable;
                                        m_TargetRegion = region;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void PickupItem(AIBotComponent bot)
        {
            if (m_TargetItem != null && m_TargetItem.item != null && m_TargetRegion != null)
            {
                // Basic pickup logic. Note: fully mocking Unturned's AddItem logic can be complex
                // We'll just try to add it to inventory Page 2 (Hands/Backpack)
                
                Item item = m_TargetItem.item;
                
                byte page = 2; // Usually 0 is primary, 1 is secondary, 2 is hands, 3 is backpack...
                
                bool added = bot.Player.inventory.tryAddItem(item, true);
                if (added)
                {
                    if (bot.Config.DebugLogging)
                        bot.Logger.LogInformation($"[Bot {bot.Profile.Id}] Picked up item: {item.id}");
                        
                    // ItemManager.askTakeItem changed in Unturned passing coordinates. 
                    // To do it properly via reflection to avoid compile issues across versions, or just use tryAddItem and destroy
                    // In real plugin, use ServerTakeItem or reflection.
                    byte x;
                    byte y;
                    if (Regions.tryGetCoordinate(m_TargetItem.transform.position, out x, out y))
                    {
                        ItemManager.ServerClearItemsInSphere(m_TargetItem.transform.position, 0.1f);
                    }
                }
                else
                {
                    if (bot.Config.DebugLogging)
                        bot.Logger.LogInformation($"[Bot {bot.Profile.Id}] Inventory full, couldn't pickup: {item.id}");
                }
            }
        }
    }
}

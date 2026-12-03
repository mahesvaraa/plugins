using UnityEngine;
using SDG.Unturned;
using System;

namespace UEssentialsOpenMod.Components
{
    public class GradualRecoveryComponent : MonoBehaviour
    {
        public Player? Player { get; private set; }
        
        private float m_PendingHealth;
        private float m_PendingFood;
        private float m_PendingWater;
        private float m_PendingVirus;

        private float m_HealthRate;
        private float m_FoodRate;
        private float m_WaterRate;
        private float m_VirusRate;

        private float m_Timer;

        public void Initialize(Player player)
        {
            Player = player;
        }

        public void AddHealth(float amount, float rate) { m_PendingHealth += amount; m_HealthRate = rate; }
        public void AddFood(float amount, float rate) { m_PendingFood += amount; m_FoodRate = rate; }
        public void AddWater(float amount, float rate) { m_PendingWater += amount; m_WaterRate = rate; }
        public void AddVirus(float amount, float rate) { m_PendingVirus += amount; m_VirusRate = rate; }

        private void Update()
        {
            if (Player == null || Player.life.isDead)
            {
                Reset();
                return;
            }

            m_Timer += Time.deltaTime;
            if (m_Timer >= 1.0f)
            {
                m_Timer -= 1.0f;
                Tick();
            }
        }

        private void Tick()
        {
            if (Player == null || Player.life.isDead)
            {
                Reset();
                return;
            }

            if (m_PendingHealth > 0)
            {
                byte amount = (byte)Mathf.Clamp(Mathf.RoundToInt(m_HealthRate), 1, (int)m_PendingHealth);
                Player!.life.askHeal(amount, false, false);
                m_PendingHealth -= amount;
            }

            if (m_PendingFood > 0)
            {
                byte amount = (byte)Mathf.Clamp(Mathf.RoundToInt(m_FoodRate), 1, (int)m_PendingFood);
                Player!.life.askEat(amount);
                m_PendingFood -= amount;
            }

            if (m_PendingWater > 0)
            {
                byte amount = (byte)Mathf.Clamp(Mathf.RoundToInt(m_WaterRate), 1, (int)m_PendingWater);
                Player!.life.askDrink(amount);
                m_PendingWater -= amount;
            }

            if (m_PendingVirus > 0)
            {
                byte amount = (byte)Mathf.Clamp(Mathf.RoundToInt(m_VirusRate), 1, (int)m_PendingVirus);
                Player!.life.askDisinfect(amount);
                m_PendingVirus -= amount;
            }
        }

        private void Reset()
        {
            m_PendingHealth = 0;
            m_PendingFood = 0;
            m_PendingWater = 0;
            m_PendingVirus = 0;
        }
    }
}

using UnityEngine;
using System.Collections.Generic;

namespace AdvancedAIBots.Components
{
    public class PatrolState : IAIBotState
    {
        private readonly List<Vector3> m_POIs = new List<Vector3>
        {
            new Vector3(-450, 50, 600),  // Seattle
            new Vector3(700, 50, -400),  // Military Base
            new Vector3(400, 50, 500),   // Heritage Farm
            new Vector3(-200, 50, -600), // Holman Isle
            new Vector3(100, 50, 100)    // Test point
        };

        private Vector3? m_GlobalTargetPOI;
        private Vector3? m_LocalTargetWaypoint;
        private float m_NextLocalWaypointTime;
        
        // Anti-stuck 
        private Vector3 m_AntiStuckLastPos;
        private float m_AntiStuckCheckTime;

        public void Enter(AIBotComponent bot)
        {
            m_AntiStuckLastPos = bot.Player.transform.position;
            m_AntiStuckCheckTime = Time.time + 10f; // проверяем каждые 10 секунд
            
            SetRandomPOI(bot);
        }

        private void SetRandomPOI(AIBotComponent bot)
        {
            m_GlobalTargetPOI = m_POIs[Random.Range(0, m_POIs.Count)];
            PickLocalWaypoint(bot);
        }

        private void PickLocalWaypoint(AIBotComponent bot)
        {
            if (!m_GlobalTargetPOI.HasValue) return;

            Vector3 botPos = bot.Player.transform.position;
            Vector3 toGlobal = m_GlobalTargetPOI.Value - botPos;
            toGlobal.y = 0;

            float distanceToGlobal = toGlobal.magnitude;

            if (distanceToGlobal < 30f)
            {
                // We are very close to the global POI, just walk directly to it
                m_LocalTargetWaypoint = m_GlobalTargetPOI.Value;
                return;
            }

            // Pick a distance for the next hop: 40-70 meters (pathfinding works very well for small hops)
            float hopDistance = Mathf.Clamp(distanceToGlobal, 30f, 70f);

            // Add some randomness (offset angle by up to 25 degrees) to make wandering look natural,
            // but strongly weighted towards the global target.
            float randomAngle = Random.Range(-25f, 25f);
            Vector3 offsetDir = Quaternion.Euler(0, randomAngle, 0) * toGlobal.normalized;

            // Compute the local waypoint
            Vector3 nextPoint = botPos + offsetDir * hopDistance;

            // Get ground height approximation (or at least keep it roughly aligned)
            nextPoint.y = botPos.y;

            m_LocalTargetWaypoint = nextPoint;
            m_NextLocalWaypointTime = Time.time + 30f; // Force recalculate if it takes too long
            bot.ClearPath(); // Force navmesh recalculation
        }

        public void Update(AIBotComponent bot)
        {
            if (bot.Target != null || bot.TargetZombie != null)
            {
                // Если заметил кого-то - переходит в преследование
                bot.ChangeState(new ChaseState());
                return;
            }

            if (m_GlobalTargetPOI.HasValue && m_LocalTargetWaypoint.HasValue)
            {
                Vector3 botPos = bot.Player.transform.position;

                // Проверяем достижение ГЛОБАЛЬНОЙ цели
                Vector3 toGlobal = m_GlobalTargetPOI.Value - botPos;
                toGlobal.y = 0;
                if (toGlobal.sqrMagnitude < 25f) // 5 метров
                {
                    SetRandomPOI(bot);
                    return;
                }

                // Проверяем достижение ЛОКАЛЬНОЙ цели или таймаут
                Vector3 toLocal = m_LocalTargetWaypoint.Value - botPos;
                toLocal.y = 0;

                // Бот дошел до локальной точки (радиус < 2 метров) или таймаут
                if (toLocal.sqrMagnitude < 4f || Time.time > m_NextLocalWaypointTime)
                {
                    PickLocalWaypoint(bot);
                    return;
                }

                // Аггрессивное анти-застревание по дистанции:
                // Если за 10 секунд бот не сдвинулся более чем на 5 метров от точки проверки
                if (Time.time > m_AntiStuckCheckTime)
                {
                    float distMoved = Vector3.Distance(botPos, m_AntiStuckLastPos);
                    if (distMoved < 5f)
                    {
                        // Бот застрял и топчется на месте. Полностью меняем глобальную цель!
                        SetRandomPOI(bot);
                        
                        m_AntiStuckLastPos = botPos;
                        m_AntiStuckCheckTime = Time.time + 10f;
                        return;
                    }
                    else
                    {
                        // Бот успешно прошел больше 5 метров за это время, обновляем точку отсчета
                        m_AntiStuckLastPos = botPos;
                        m_AntiStuckCheckTime = Time.time + 10f;
                    }
                }

                // Движемся к локальной точке
                bot.NavigateTo(m_LocalTargetWaypoint.Value);
            }
        }

        public void Exit(AIBotComponent bot) { }
    }
}

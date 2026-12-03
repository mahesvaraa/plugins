#nullable enable
using System.Collections.Generic;
using RoadGps3D.Models;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Graph
{
    public static class RoadGraphBuilder
    {
        private struct RoadEndpoint
        {
            public RoadNode Node;
            public Vector3 OutwardDirection;
            public int RoadIndex;

            public RoadEndpoint(RoadNode node, Vector3 outwardDir, int roadIndex)
            {
                Node = node;
                OutwardDirection = outwardDir;
                RoadIndex = roadIndex;
            }
        }

        public static RoadGraph Build(RoadGpsConfig config)
        {
            var graph = new RoadGraph();

            if (!Level.isLoaded)
            {
                return graph;
            }

            int nextNodeId = 0;
            var allRoadNodes = new List<List<RoadNode>>();

            // 1. Сэмплирование всех дорог карты
            for (int roadIndex = 0; ; roadIndex++)
            {
                Road road = LevelRoads.getRoad(roadIndex);
                if (road == null) break;

                if (road.joints == null || road.joints.Count < 2)
                    continue;

                int segmentCount = road.isLoop ? road.joints.Count : road.joints.Count - 1;
                var roadNodes = new List<RoadNode>();

                for (int seg = 0; seg < segmentCount; seg++)
                {
                    // Оценка длины сегмента
                    float segLen = 0f;
                    Vector3 prevSample = road.getPosition(seg, 0f);
                    const int subSamples = 16;
                    for (int k = 1; k <= subSamples; k++)
                    {
                        Vector3 sample = road.getPosition(seg, (float)k / subSamples);
                        segLen += Vector3.Distance(prevSample, sample);
                        prevSample = sample;
                    }

                    int steps = Mathf.Max(1, Mathf.RoundToInt(segLen / Mathf.Max(3f, config.SamplingStepMeters)));

                    for (int s = 0; s < steps; s++)
                    {
                        float localT = (float)s / steps;
                        Vector3 rawPos = road.getPosition(seg, localT);
                        Vector3 snappedPos = SnapToRoadSurface(road, seg, rawPos, out Vector3 normal);

                        var node = new RoadNode(nextNodeId++, roadIndex, seg, snappedPos, normal);
                        graph.AddNode(node);
                        roadNodes.Add(node);
                    }

                    // Если это последний сегмент незамкнутой дороги, добавляем конечную точку
                    if (!road.isLoop && seg == segmentCount - 1)
                    {
                        Vector3 rawPos = road.getPosition(seg, 1.0f);
                        Vector3 snappedPos = SnapToRoadSurface(road, seg, rawPos, out Vector3 normal);

                        var node = new RoadNode(nextNodeId++, roadIndex, seg, snappedPos, normal);
                        graph.AddNode(node);
                        roadNodes.Add(node);
                    }
                }

                // Связывание последовательных узлов вдоль текущей дороги
                for (int i = 0; i < roadNodes.Count - 1; i++)
                {
                    var a = roadNodes[i];
                    var b = roadNodes[i + 1];
                    float dist = Vector3.Distance(a.Position, b.Position);
                    graph.AddEdge(a.Id, b.Id, dist, false);
                    graph.AddEdge(b.Id, a.Id, dist, false);
                }

                // Замыкание кольцевой дороги
                if (road.isLoop && roadNodes.Count > 2)
                {
                    var first = roadNodes[0];
                    var last = roadNodes[roadNodes.Count - 1];
                    float dist = Vector3.Distance(first.Position, last.Position);
                    graph.AddEdge(last.Id, first.Id, dist, false);
                    graph.AddEdge(first.Id, last.Id, dist, false);
                }

                if (roadNodes.Count > 0)
                {
                    allRoadNodes.Add(roadNodes);
                }
            }

            // 2. Сшивка перекрёстков (без создания диагональных паутин сквозь городские кварталы)
            WeldIntersections(graph, config, allRoadNodes);

            // 3. Автоматическое соединение концов дорог через мосты и проливы
            BridgeRoadGapsAndBridges(graph, config, allRoadNodes, ref nextNodeId);

            // 4. Финальное объединение разрозненных компонент графа (до 280м для связи городов с шоссе)
            BridgeDisconnectedComponents(graph, config, maxBridgeDist: 280f, ref nextNodeId);

            return graph;
        }

        private static void WeldIntersections(RoadGraph graph, RoadGpsConfig config, List<List<RoadNode>> allRoadNodes)
        {
            float maxRadius = config.IntersectionConnectRadius;
            float heightTolerance = config.IntersectionHeightTolerance;
            var nearby = new List<RoadNode>();

            // А. Сшивка концов дорог (T-образные перекрёстки):
            // Конец одной улицы соединяется только с БЛИЖАЙШИМ узлом пересекаемой улицы
            for (int r = 0; r < allRoadNodes.Count; r++)
            {
                var nodes = allRoadNodes[r];
                if (nodes.Count == 0) continue;

                RoadNode[] endpoints = { nodes[0], nodes[nodes.Count - 1] };
                foreach (var ep in endpoints)
                {
                    graph.FindNodesInRadius(ep.Position, maxRadius, heightTolerance, nearby);
                    RoadNode? closestOther = null;
                    float closestDist = float.MaxValue;

                    for (int k = 0; k < nearby.Count; k++)
                    {
                        var candidate = nearby[k];
                        if (candidate.RoadIndex == ep.RoadIndex && ep.RoadIndex != -1) continue;

                        float d = Vector3.Distance(ep.Position, candidate.Position);
                        if (d < closestDist)
                        {
                            closestDist = d;
                            closestOther = candidate;
                        }
                    }

                    if (closestOther != null)
                    {
                        graph.AddEdge(ep.Id, closestOther.Id, closestDist + 0.5f, true);
                        graph.AddEdge(closestOther.Id, ep.Id, closestDist + 0.5f, true);
                    }
                }
            }

            // Б. Сшивка перекрещивающихся дорог (X-образные перекрёстки):
            // Ищем точку физического пересечения между парами дорог (дистанция <= 12м, не параллельные)
            for (int r1 = 0; r1 < allRoadNodes.Count; r1++)
            {
                var list1 = allRoadNodes[r1];
                if (list1.Count < 2) continue;

                for (int r2 = r1 + 1; r2 < allRoadNodes.Count; r2++)
                {
                    var list2 = allRoadNodes[r2];
                    if (list2.Count < 2) continue;

                    RoadNode? bestNode1 = null;
                    RoadNode? bestNode2 = null;
                    float minCrossDist = float.MaxValue;

                    for (int i = 0; i < list1.Count; i++)
                    {
                        var n1 = list1[i];
                        for (int j = 0; j < list2.Count; j++)
                        {
                            var n2 = list2[j];
                            if (Mathf.Abs(n1.Position.y - n2.Position.y) > heightTolerance) continue;

                            float dx = n1.Position.x - n2.Position.x;
                            float dz = n1.Position.z - n2.Position.z;
                            float hDist = Mathf.Sqrt(dx * dx + dz * dz);

                            if (hDist < minCrossDist && hDist <= 12.0f)
                            {
                                // Проверка направления: исключаем параллельные улицы
                                Vector3 dir1 = (i < list1.Count - 1 ? list1[i + 1].Position - n1.Position : n1.Position - list1[i - 1].Position).normalized;
                                Vector3 dir2 = (j < list2.Count - 1 ? list2[j + 1].Position - n2.Position : n2.Position - list2[j - 1].Position).normalized;
                                float dot = Vector3.Dot(dir1, dir2);

                                if (Mathf.Abs(dot) <= 0.88f)
                                {
                                    minCrossDist = hDist;
                                    bestNode1 = n1;
                                    bestNode2 = n2;
                                }
                            }
                        }
                    }

                    if (bestNode1 != null && bestNode2 != null)
                    {
                        float cost = minCrossDist + 0.5f;
                        graph.AddEdge(bestNode1.Id, bestNode2.Id, cost, true);
                        graph.AddEdge(bestNode2.Id, bestNode1.Id, cost, true);
                    }
                }
            }
        }

        private static void BridgeRoadGapsAndBridges(RoadGraph graph, RoadGpsConfig config, List<List<RoadNode>> allRoadNodes, ref int nextNodeId)
        {
            var endpoints = new List<RoadEndpoint>();

            for (int r = 0; r < allRoadNodes.Count; r++)
            {
                var nodes = allRoadNodes[r];
                if (nodes.Count < 2) continue;

                Road road = LevelRoads.getRoad(r);
                if (road != null && road.isLoop) continue;

                Vector3 dirStart = (nodes[0].Position - nodes[1].Position).normalized;
                endpoints.Add(new RoadEndpoint(nodes[0], dirStart, r));

                Vector3 dirEnd = (nodes[nodes.Count - 1].Position - nodes[nodes.Count - 2].Position).normalized;
                endpoints.Add(new RoadEndpoint(nodes[nodes.Count - 1], dirEnd, r));
            }

            var bridgedPairs = new HashSet<(int, int)>();

            for (int i = 0; i < endpoints.Count; i++)
            {
                var epA = endpoints[i];
                RoadEndpoint? bestPartner = null;
                float bestScore = float.MinValue;
                float bestDist = 0f;

                for (int j = 0; j < endpoints.Count; j++)
                {
                    if (i == j) continue;
                    var epB = endpoints[j];
                    if (epA.RoadIndex == epB.RoadIndex) continue;

                    int minId = Mathf.Min(epA.Node.Id, epB.Node.Id);
                    int maxId = Mathf.Max(epA.Node.Id, epB.Node.Id);
                    if (bridgedPairs.Contains((minId, maxId))) continue;

                    float dx = epA.Node.Position.x - epB.Node.Position.x;
                    float dz = epA.Node.Position.z - epB.Node.Position.z;
                    float hDist = Mathf.Sqrt(dx * dx + dz * dz);
                    float dY = Mathf.Abs(epA.Node.Position.y - epB.Node.Position.y);

                    if (hDist < 15f || hDist > 260f || dY > 12f)
                        continue;

                    Vector3 dirAB = (epB.Node.Position - epA.Node.Position).normalized;
                    float dotA = Vector3.Dot(epA.OutwardDirection, dirAB);
                    float dotB = Vector3.Dot(epB.OutwardDirection, -dirAB);

                    bool isBridgeAligned = (dotA > 0.35f && dotB > 0.35f) || (hDist <= 65f && (dotA > 0f || dotB > 0f));
                    if (!isBridgeAligned)
                        continue;

                    float score = (dotA + dotB) / (1.0f + hDist * 0.005f);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestPartner = epB;
                        bestDist = hDist;
                    }
                }

                if (bestPartner.HasValue)
                {
                    var partner = bestPartner.Value;
                    int minId = Mathf.Min(epA.Node.Id, partner.Node.Id);
                    int maxId = Mathf.Max(epA.Node.Id, partner.Node.Id);
                    bridgedPairs.Add((minId, maxId));

                    CreateBridgeSegment(graph, config, epA.Node, partner.Node, bestDist, ref nextNodeId);
                }
            }
        }

        private static void CreateBridgeSegment(RoadGraph graph, RoadGpsConfig config, RoadNode fromNode, RoadNode toNode, float totalDist, ref int nextNodeId)
        {
            int steps = Mathf.Max(2, Mathf.RoundToInt(totalDist / Mathf.Max(4f, config.SamplingStepMeters)));
            var segmentNodes = new List<RoadNode> { fromNode };

            for (int s = 1; s < steps; s++)
            {
                float t = (float)s / steps;
                Vector3 p = Vector3.Lerp(fromNode.Position, toNode.Position, t);

                // Ищем коллизию полотна моста/дороги (строго без GROUND, чтобы не падать на дно воды)
                const int bridgeMask = RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.ENVIRONMENT | RayMasks.STRUCTURE;
                if (Physics.Raycast(p + Vector3.up * 3.0f, Vector3.down, out RaycastHit hit, 6.0f, bridgeMask))
                {
                    p = hit.point;
                }

                var bridgeNode = new RoadNode(nextNodeId++, -1, -1, p, Vector3.up);
                graph.AddNode(bridgeNode);
                segmentNodes.Add(bridgeNode);
            }

            segmentNodes.Add(toNode);

            for (int k = 0; k < segmentNodes.Count - 1; k++)
            {
                var a = segmentNodes[k];
                var b = segmentNodes[k + 1];
                float d = Vector3.Distance(a.Position, b.Position);
                graph.AddEdge(a.Id, b.Id, d, true);
                graph.AddEdge(b.Id, a.Id, d, true);
            }
        }

        private static void BridgeDisconnectedComponents(RoadGraph graph, RoadGpsConfig config, float maxBridgeDist, ref int nextNodeId)
        {
            if (graph.NodeCount == 0) return;
            float maxBridgeDistSqr = maxBridgeDist * maxBridgeDist;

            // Итеративное объединение: находим кратчайшее расстояние между несвязанными компонентами
            // и строим непрерывную дорогу до тех пор, пока все доступные компоненты не будут объединены
            while (true)
            {
                int n = graph.NodeCount;
                int[] component = new int[n];
                for (int i = 0; i < n; i++) component[i] = -1;

                int compCount = 0;
                var queue = new Queue<int>();

                for (int i = 0; i < n; i++)
                {
                    if (component[i] != -1) continue;

                    int curComp = compCount++;
                    component[i] = curComp;
                    queue.Enqueue(i);

                    while (queue.Count > 0)
                    {
                        int curr = queue.Dequeue();
                        var node = graph.GetNode(curr);
                        if (node == null) continue;

                        for (int e = 0; e < node.Edges.Count; e++)
                        {
                            int target = node.Edges[e].TargetNodeId;
                            if (target >= 0 && target < n && component[target] == -1)
                            {
                                component[target] = curComp;
                                queue.Enqueue(target);
                            }
                        }
                    }
                }

                if (compCount <= 1) break;

                var compNodes = new Dictionary<int, List<RoadNode>>();
                for (int i = 0; i < n; i++)
                {
                    int c = component[i];
                    if (!compNodes.TryGetValue(c, out var list))
                    {
                        list = new List<RoadNode>();
                        compNodes[c] = list;
                    }
                    compNodes[c].Add(graph.Nodes[i]);
                }

                RoadNode? bestGlobalA = null;
                RoadNode? bestGlobalB = null;
                float bestGlobalDistSqr = float.MaxValue;

                for (int c1 = 0; c1 < compCount; c1++)
                {
                    if (!compNodes.TryGetValue(c1, out var list1)) continue;

                    for (int c2 = c1 + 1; c2 < compCount; c2++)
                    {
                        if (!compNodes.TryGetValue(c2, out var list2)) continue;

                        for (int i = 0; i < list1.Count; i++)
                        {
                            var a = list1[i];
                            for (int j = 0; j < list2.Count; j++)
                            {
                                var b = list2[j];
                                if (Mathf.Abs(a.Position.y - b.Position.y) > 12.0f) continue;

                                float dx = a.Position.x - b.Position.x;
                                float dz = a.Position.z - b.Position.z;
                                float hSqr = dx * dx + dz * dz;

                                if (hSqr < bestGlobalDistSqr && hSqr <= maxBridgeDistSqr)
                                {
                                    bestGlobalDistSqr = hSqr;
                                    bestGlobalA = a;
                                    bestGlobalB = b;
                                }
                            }
                        }
                    }
                }

                if (bestGlobalA != null && bestGlobalB != null)
                {
                    float dist = Mathf.Sqrt(bestGlobalDistSqr);
                    CreateBridgeSegment(graph, config, bestGlobalA, bestGlobalB, dist, ref nextNodeId);
                }
                else
                {
                    break;
                }
            }
        }

        private static Vector3 SnapToRoadSurface(Road road, int seg, Vector3 rawPos, out Vector3 normal)
        {
            RoadJoint? jointA = (road.joints != null && seg < road.joints.Count) ? road.joints[seg] : null;
            RoadJoint? jointB = (road.joints != null)
                ? (road.isLoop && seg == road.joints.Count - 1
                    ? road.joints[0]
                    : (seg + 1 < road.joints.Count ? road.joints[seg + 1] : null))
                : null;

            bool isElevated = (jointA != null && jointA.ignoreTerrain) || (jointB != null && jointB.ignoreTerrain);
            float groundHeight = LevelGround.getHeight(rawPos);

            // Если сегмент помечен как игнорирующий рельеф (мост) или точка сплайна значительно выше земли
            if (isElevated || rawPos.y > groundHeight + 1.8f)
            {
                // Ищем коллизию полотна моста / настила (СТРОГО БЕЗ RayMasks.GROUND, чтобы луч не падал на дно реки!)
                const int bridgeMask = RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.ENVIRONMENT | RayMasks.STRUCTURE;
                if (Physics.Raycast(rawPos + Vector3.up * 2.0f, Vector3.down, out RaycastHit hit, 4.5f, bridgeMask))
                {
                    normal = hit.normal;
                    return hit.point;
                }

                // Если отдельного коллайдера нет, используем точную расчетную высоту сплайна моста
                normal = Vector3.up;
                return rawPos;
            }

            // Обычная наземная дорога
            const int groundMask = RayMasks.GROUND | RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.ENVIRONMENT;
            if (Physics.Raycast(rawPos + Vector3.up * 3.0f, Vector3.down, out RaycastHit hitGround, 6.0f, groundMask))
            {
                normal = hitGround.normal;
                return hitGround.point;
            }

            rawPos.y = groundHeight;
            normal = Vector3.up;
            return rawPos;
        }
    }
}

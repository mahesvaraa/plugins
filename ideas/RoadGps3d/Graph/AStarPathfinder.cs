#nullable enable
using System;
using System.Collections.Generic;
using RoadGps3D.Models;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Graph
{
    public static class AStarPathfinder
    {
        private struct HeapItem : IComparable<HeapItem>
        {
            public int NodeId;
            public float Priority;

            public HeapItem(int nodeId, float priority)
            {
                NodeId = nodeId;
                Priority = priority;
            }

            public int CompareTo(HeapItem other) => Priority.CompareTo(other.Priority);
        }

        private class MinHeap
        {
            private HeapItem[] _items;
            private int _count;

            public int Count => _count;

            public MinHeap(int capacity = 128)
            {
                _items = new HeapItem[capacity];
                _count = 0;
            }

            public void Push(int nodeId, float priority)
            {
                if (_count == _items.Length)
                {
                    Array.Resize(ref _items, _items.Length * 2);
                }

                _items[_count] = new HeapItem(nodeId, priority);
                HeapifyUp(_count);
                _count++;
            }

            public int Pop()
            {
                if (_count == 0) throw new InvalidOperationException("Heap is empty");
                int result = _items[0].NodeId;
                _count--;
                if (_count > 0)
                {
                    _items[0] = _items[_count];
                    HeapifyDown(0);
                }
                return result;
            }

            private void HeapifyUp(int index)
            {
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (_items[index].Priority < _items[parent].Priority)
                    {
                        var temp = _items[index];
                        _items[index] = _items[parent];
                        _items[parent] = temp;
                        index = parent;
                    }
                    else break;
                }
            }

            private void HeapifyDown(int index)
            {
                while (true)
                {
                    int left = 2 * index + 1;
                    int right = 2 * index + 2;
                    int smallest = index;

                    if (left < _count && _items[left].Priority < _items[smallest].Priority)
                        smallest = left;
                    if (right < _count && _items[right].Priority < _items[smallest].Priority)
                        smallest = right;

                    if (smallest != index)
                    {
                        var temp = _items[index];
                        _items[index] = _items[smallest];
                        _items[smallest] = temp;
                        index = smallest;
                    }
                    else break;
                }
            }
        }

        public static List<RoadNode>? FindPath(RoadGraph graph, RoadNode startNode, RoadNode endNode)
        {
            if (startNode == endNode)
                return new List<RoadNode> { startNode };

            int n = graph.NodeCount;
            float[] gScore = new float[n];
            for (int i = 0; i < n; i++) gScore[i] = float.MaxValue;

            int[] cameFrom = new int[n];
            for (int i = 0; i < n; i++) cameFrom[i] = -1;

            var openSet = new MinHeap(256);
            gScore[startNode.Id] = 0f;
            openSet.Push(startNode.Id, Vector3.Distance(startNode.Position, endNode.Position));

            var closedSet = new HashSet<int>();
            int closestReachableId = startNode.Id;
            float closestDistToEnd = Vector3.Distance(startNode.Position, endNode.Position);

            while (openSet.Count > 0)
            {
                int currentId = openSet.Pop();
                if (currentId == endNode.Id)
                {
                    return ReconstructPath(graph, cameFrom, currentId);
                }

                if (!closedSet.Add(currentId))
                    continue;

                var currentNode = graph.GetNode(currentId);
                if (currentNode == null) continue;

                float distToTarget = Vector3.Distance(currentNode.Position, endNode.Position);
                if (distToTarget < closestDistToEnd)
                {
                    closestDistToEnd = distToTarget;
                    closestReachableId = currentId;
                }

                float currentG = gScore[currentId];

                for (int i = 0; i < currentNode.Edges.Count; i++)
                {
                    var edge = currentNode.Edges[i];
                    int neighborId = edge.TargetNodeId;
                    if (closedSet.Contains(neighborId))
                        continue;

                    float tentativeG = currentG + edge.Cost;
                    if (tentativeG < gScore[neighborId])
                    {
                        cameFrom[neighborId] = currentId;
                        gScore[neighborId] = tentativeG;
                        var neighborNode = graph.GetNode(neighborId);
                        float h = neighborNode != null
                            ? Vector3.Distance(neighborNode.Position, endNode.Position)
                            : 0f;
                        openSet.Push(neighborId, tentativeG + h);
                    }
                }
            }

            // Если путь прямо до endNode не найден, но пройден значительный кусок по дорогам
            if (closestReachableId != startNode.Id)
            {
                return ReconstructPath(graph, cameFrom, closestReachableId);
            }

            return null;
        }

        private static List<RoadNode> ReconstructPath(RoadGraph graph, int[] cameFrom, int currentId)
        {
            var path = new List<RoadNode>();
            int cur = currentId;
            while (cur != -1)
            {
                var node = graph.GetNode(cur);
                if (node != null) path.Add(node);
                cur = cameFrom[cur];
            }
            path.Reverse();
            return path;
        }

        public static List<Vector3> BuildRoute(
            RoadGraph graph,
            Vector3 startPos,
            Vector3 endPos,
            RoadGpsConfig config,
            out string? statusMessage)
        {
            statusMessage = null;
            float directDist = Vector3.Distance(startPos, endPos);

            if (directDist < 30f || graph.NodeCount == 0)
            {
                return BuildStraightLineRoute(startPos, endPos, config.SamplingStepMeters);
            }

            var startNode = graph.FindNearestNode(startPos, 2000f);
            var endNode = graph.FindNearestNode(endPos, 2000f);

            if (startNode == null || endNode == null)
            {
                statusMessage = "Точка вне дорожной сети, маршрут проложен по прямой.";
                return BuildStraightLineRoute(startPos, endPos, config.SamplingStepMeters);
            }

            var nodePath = FindPath(graph, startNode, endNode);
            if (nodePath == null || nodePath.Count == 0)
            {
                statusMessage = "Нет связи по дорогам, маршрут проложен по прямой.";
                return BuildStraightLineRoute(startPos, endPos, config.SamplingStepMeters);
            }

            var waypoints = new List<Vector3>();

            // 1. Отрезок от позиции игрока до первого узла дороги
            float distToStartNode = Vector3.Distance(startPos, startNode.Position);
            if (distToStartNode > 12f)
            {
                int steps = Mathf.Max(1, Mathf.RoundToInt(distToStartNode / config.SamplingStepMeters));
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps;
                    Vector3 p = Vector3.Lerp(startPos, startNode.Position, t);
                    p = SnapApproachPoint(p, startPos, startNode.Position);
                    waypoints.Add(p);
                }
            }
            else
            {
                waypoints.Add(startPos);
            }

            // 2. Узлы пути по дорогам
            for (int i = 0; i < nodePath.Count; i++)
            {
                waypoints.Add(nodePath[i].Position);
            }

            // 3. Отрезок от последнего найденного узла дороги до конечной цели
            Vector3 lastRoadPos = nodePath[nodePath.Count - 1].Position;
            float distToEnd = Vector3.Distance(lastRoadPos, endPos);
            if (distToEnd > 12f)
            {
                int steps = Mathf.Max(1, Mathf.RoundToInt(distToEnd / config.SamplingStepMeters));
                for (int s = 1; s <= steps; s++)
                {
                    float t = (float)s / steps;
                    Vector3 p = Vector3.Lerp(lastRoadPos, endPos, t);
                    p = SnapApproachPoint(p, lastRoadPos, endPos);
                    waypoints.Add(p);
                }
            }
            else
            {
                waypoints.Add(endPos);
            }

            return DeduplicateWaypoints(waypoints, 3.0f);
        }

        private static List<Vector3> BuildStraightLineRoute(Vector3 start, Vector3 end, float stepMeters)
        {
            var list = new List<Vector3>();
            float totalDist = Vector3.Distance(start, end);
            int steps = Mathf.Max(2, Mathf.RoundToInt(totalDist / Mathf.Max(5f, stepMeters)));

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector3 p = Vector3.Lerp(start, end, t);
                p = SnapApproachPoint(p, start, end);
                list.Add(p);
            }

            return list;
        }

        private static Vector3 SnapApproachPoint(Vector3 p, Vector3 refA, Vector3 refB)
        {
            float ground = LevelGround.getHeight(p);
            float avgElev = (refA.y + refB.y) * 0.5f;

            // Если отрезок находится на возвышении / мосту
            if (avgElev > ground + 1.8f && p.y > ground + 1.5f)
            {
                const int bridgeMask = RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.ENVIRONMENT | RayMasks.STRUCTURE;
                if (Physics.Raycast(p + Vector3.up * 2.0f, Vector3.down, out RaycastHit hit, 4.5f, bridgeMask))
                {
                    return hit.point;
                }
                return p;
            }

            const int groundMask = RayMasks.GROUND | RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.ENVIRONMENT;
            if (Physics.Raycast(p + Vector3.up * 3.0f, Vector3.down, out RaycastHit hitGround, 6.0f, groundMask))
            {
                return hitGround.point;
            }

            p.y = ground;
            return p;
        }

        private static List<Vector3> DeduplicateWaypoints(List<Vector3> points, float minSpacing)
        {
            if (points.Count <= 2) return points;

            var filtered = new List<Vector3>(points.Count) { points[0] };
            float minSpacingSqr = minSpacing * minSpacing;

            for (int i = 1; i < points.Count - 1; i++)
            {
                if ((points[i] - filtered[filtered.Count - 1]).sqrMagnitude >= minSpacingSqr)
                {
                    filtered.Add(points[i]);
                }
            }

            if ((points[points.Count - 1] - filtered[filtered.Count - 1]).sqrMagnitude >= 1.0f)
            {
                filtered.Add(points[points.Count - 1]);
            }
            else
            {
                filtered[filtered.Count - 1] = points[points.Count - 1];
            }

            return filtered;
        }
    }
}

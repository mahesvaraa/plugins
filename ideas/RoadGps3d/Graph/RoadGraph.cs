#nullable enable
using System;
using System.Collections.Generic;
using RoadGps3D.Models;
using UnityEngine;

namespace RoadGps3D.Graph
{
    public class RoadGraph
    {
        private readonly List<RoadNode> _nodes = new();
        private readonly Dictionary<(int, int), List<RoadNode>> _spatialGrid = new();
        private readonly float _gridCellSize = 35f;

        public IReadOnlyList<RoadNode> Nodes => _nodes;
        public int NodeCount => _nodes.Count;
        public int RoadCount { get; private set; }
        public int EdgeCount { get; private set; }
        public int IntersectionCount { get; private set; }

        public void Clear()
        {
            _nodes.Clear();
            _spatialGrid.Clear();
            RoadCount = 0;
            EdgeCount = 0;
            IntersectionCount = 0;
        }

        public RoadNode? GetNode(int id)
        {
            if (id >= 0 && id < _nodes.Count)
                return _nodes[id];
            return null;
        }

        public void AddNode(RoadNode node)
        {
            _nodes.Add(node);

            var cell = GetCell(node.Position);
            if (!_spatialGrid.TryGetValue(cell, out var list))
            {
                list = new List<RoadNode>();
                _spatialGrid[cell] = list;
            }
            list.Add(node);

            if (node.RoadIndex + 1 > RoadCount)
            {
                RoadCount = node.RoadIndex + 1;
            }
        }

        public void AddEdge(int fromNodeId, int toNodeId, float cost, bool isIntersection = false)
        {
            if (fromNodeId < 0 || fromNodeId >= _nodes.Count || toNodeId < 0 || toNodeId >= _nodes.Count)
                return;

            _nodes[fromNodeId].AddEdge(toNodeId, cost, isIntersection);
            EdgeCount++;
            if (isIntersection)
            {
                IntersectionCount++;
            }
        }

        public RoadNode? FindNearestNode(Vector3 position, float maxRadius = 1500f)
        {
            float maxRadiusSqr = maxRadius * maxRadius;
            float bestDistSqr = float.MaxValue;
            RoadNode? bestNode = null;

            int cellRadius = Mathf.CeilToInt(maxRadius / _gridCellSize);
            var centerCell = GetCell(position);

            for (int dx = -cellRadius; dx <= cellRadius; dx++)
            {
                for (int dz = -cellRadius; dz <= cellRadius; dz++)
                {
                    var cell = (centerCell.Item1 + dx, centerCell.Item2 + dz);
                    if (!_spatialGrid.TryGetValue(cell, out var list))
                        continue;

                    for (int i = 0; i < list.Count; i++)
                    {
                        var node = list[i];
                        float diffX = node.Position.x - position.x;
                        float diffZ = node.Position.z - position.z;
                        float hDistSqr = diffX * diffX + diffZ * diffZ;

                        if (hDistSqr <= maxRadiusSqr)
                        {
                            float diffY = node.Position.y - position.y;
                            float weightedDistSqr = hDistSqr + diffY * diffY * 0.25f;
                            if (weightedDistSqr < bestDistSqr)
                            {
                                bestDistSqr = weightedDistSqr;
                                bestNode = node;
                            }
                        }
                    }
                }
            }

            return bestNode;
        }

        public void FindNodesInRadius(Vector3 position, float radius, float heightTolerance, List<RoadNode> results)
        {
            results.Clear();
            float radiusSqr = radius * radius;
            int cellRadius = Mathf.CeilToInt(radius / _gridCellSize);
            var centerCell = GetCell(position);

            for (int dx = -cellRadius; dx <= cellRadius; dx++)
            {
                for (int dz = -cellRadius; dz <= cellRadius; dz++)
                {
                    var cell = (centerCell.Item1 + dx, centerCell.Item2 + dz);
                    if (!_spatialGrid.TryGetValue(cell, out var list))
                        continue;

                    for (int i = 0; i < list.Count; i++)
                    {
                        var node = list[i];
                        float diffX = node.Position.x - position.x;
                        float diffZ = node.Position.z - position.z;
                        float hDistSqr = diffX * diffX + diffZ * diffZ;

                        if (hDistSqr <= radiusSqr && Mathf.Abs(node.Position.y - position.y) <= heightTolerance)
                        {
                            results.Add(node);
                        }
                    }
                }
            }
        }

        public (int, int) GetCell(Vector3 position)
        {
            int cx = Mathf.FloorToInt(position.x / _gridCellSize);
            int cz = Mathf.FloorToInt(position.z / _gridCellSize);
            return (cx, cz);
        }
    }
}

#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace RoadGps3D.Models
{
    public class RoadNode
    {
        public int Id { get; }
        public int RoadIndex { get; }
        public int SegmentIndex { get; }
        public Vector3 Position { get; }
        public Vector3 GroundNormal { get; }
        public List<RoadEdge> Edges { get; }

        public RoadNode(int id, int roadIndex, int segmentIndex, Vector3 position, Vector3 groundNormal)
        {
            Id = id;
            RoadIndex = roadIndex;
            SegmentIndex = segmentIndex;
            Position = position;
            GroundNormal = groundNormal;
            Edges = new List<RoadEdge>();
        }

        public void AddEdge(int targetNodeId, float cost, bool isIntersection = false)
        {
            for (int i = 0; i < Edges.Count; i++)
            {
                if (Edges[i].TargetNodeId == targetNodeId)
                    return; // Avoid duplicate edges
            }
            Edges.Add(new RoadEdge(targetNodeId, cost, isIntersection));
        }
    }
}

#nullable enable

namespace RoadGps3D.Models
{
    public class RoadEdge
    {
        public int TargetNodeId { get; }
        public float Cost { get; }
        public bool IsIntersection { get; }

        public RoadEdge(int targetNodeId, float cost, bool isIntersection = false)
        {
            TargetNodeId = targetNodeId;
            Cost = cost;
            IsIntersection = isIntersection;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Rails
{
    // Where a cart is on the network: a segment, a distance along it and the way it goes.
    // It only knows the geometry. Speed and the choices of the rider belong to the cart.
    public class RailTracker
    {
        readonly RailNetwork network;

        public Segment Segment { get; private set; }
        public float Distance { get; private set; }
        public int Direction { get; set; } = 1;   // +1 where distance grows, -1 back

        public RailTracker(RailNetwork network) => this.network = network;

        public Vector3 Position => Segment.PointAt(Distance);
        public Vector3 Heading => Segment.TangentAt(Distance) * Direction;
        public Vector3 Track => Segment.TangentAt(Distance);   // does not depend on the direction
        public float RemainingToEnd => Direction > 0 ? Segment.Length - Distance : Distance;
        public string EndNode => Direction > 0 ? Segment.end : Segment.start;

        public bool CanGo(int direction) => direction > 0 ? Distance < Segment.Length - 0.05f : Distance > 0.05f;

        public void PlaceAt(Stop stop)
        {
            Segment = stop.segment;
            Distance = stop.distance;
        }

        // The next stop ahead on this segment, and how far it is.
        public Stop NextStop(out float remaining)
        {
            Stop found = null;
            remaining = float.MaxValue;
            foreach (var stop in network.Stops)
            {
                if (stop.segment != Segment) continue;
                float ahead = (stop.distance - Distance) * Direction;
                if (ahead <= 0.3f || ahead >= remaining) continue;   // the one it stands on does not count
                found = stop;
                remaining = ahead;
            }
            return found;
        }

        // The other segments that meet where this one ends.
        public List<Link> Options()
        {
            var options = network.LinksAt(EndNode);
            options.RemoveAll(link => link.segment == Segment);
            return options;
        }

        public void Move(float meters) =>
            Distance = Mathf.Clamp(Distance + meters * Direction, 0f, Segment.Length);

        public void Snap(Stop stop) => PlaceAt(stop);

        public void Take(Link link)
        {
            Segment = link.segment;
            Distance = link.StartDistance;
            Direction = link.Direction;
        }
    }
}

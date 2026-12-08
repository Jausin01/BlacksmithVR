using UnityEngine;

namespace BlacksmithMap.Rails
{
    // One stretch of track between two nodes (a fork or the end of the line), as a line of points.
    public sealed class Segment
    {
        public readonly string name, start, end;
        readonly Vector3[] points;
        readonly float[] along;   // distance from the first point to each point

        public Segment(string name, string start, string end, Vector3[] points)
        {
            this.name = name;
            this.start = start;
            this.end = end;
            this.points = points;

            along = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                along[i] = along[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        }

        public float Length => along[along.Length - 1];
        public int Count => points.Length;
        public Vector3 Point(int index) => points[index];

        public Vector3 PointAt(float distance)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            int i = IndexAt(distance);
            float span = along[i + 1] - along[i];
            return Vector3.Lerp(points[i], points[i + 1], span > 0f ? (distance - along[i]) / span : 0f);
        }

        // The way the track runs where distance grows, flat on the ground.
        public Vector3 TangentAt(float distance)
        {
            var direction = points[IndexAt(Mathf.Clamp(distance, 0f, Length)) + 1] - points[IndexAt(Mathf.Clamp(distance, 0f, Length))];
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
        }

        // The distance of the point of the line that is closest to a position.
        public float NearestDistance(Vector3 position, out float gap)
        {
            int best = 0;
            gap = float.MaxValue;
            for (int i = 0; i < points.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(points[i].x, points[i].z), new Vector2(position.x, position.z));
                if (d >= gap) continue;
                gap = d;
                best = i;
            }
            return along[best];
        }

        int IndexAt(float distance)
        {
            int low = 0, high = along.Length - 2;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (along[middle] <= distance) low = middle;
                else high = middle - 1;
            }
            return low;
        }
    }

    // A place where the cart can stop.
    public sealed class Stop
    {
        public readonly string name;
        public readonly Segment segment;
        public readonly float distance;

        public Stop(string name, Segment segment, float distance)
        {
            this.name = name;
            this.segment = segment;
            this.distance = distance;
        }
    }

    // A segment that leaves a node, from its start or from its end.
    public readonly struct Link
    {
        public readonly Segment segment;
        public readonly bool atStart;

        public Link(Segment segment, bool atStart)
        {
            this.segment = segment;
            this.atStart = atStart;
        }

        // The way a cart goes when it takes this link.
        public int Direction => atStart ? 1 : -1;
        public float StartDistance => atStart ? 0f : segment.Length;
        public Vector3 Heading => segment.TangentAt(StartDistance) * Direction;
    }
}

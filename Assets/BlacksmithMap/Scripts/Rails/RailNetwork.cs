using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Rails
{
    // The tracks of the map: segments that meet at nodes, and the places where the cart stops.
    // The data is a JSON file (Data/rail_network.json) made from the map's rail paths.
    public class RailNetwork : MonoBehaviour
    {
        [Serializable] class SegmentData { public string name, start, end; public Vector3[] points; }
        [Serializable] class StopData { public string name; public Vector3 position; }
        [Serializable] class NetworkData { public SegmentData[] segments; public StopData[] stops; }

        [SerializeField] TextAsset data;

        readonly List<Segment> segments = new List<Segment>();
        readonly List<Stop> stops = new List<Stop>();
        bool loaded;

        public IReadOnlyList<Segment> Segments { get { Load(); return segments; } }
        public IReadOnlyList<Stop> Stops { get { Load(); return stops; } }

        void Awake() => Load();
        void OnValidate() => loaded = false;

        public Stop FindStop(string stopName)
        {
            foreach (var stop in Stops)
                if (stop.name == stopName) return stop;
            return null;
        }

        // Every segment that starts or ends at a node.
        public List<Link> LinksAt(string node)
        {
            var links = new List<Link>();
            foreach (var segment in Segments)
            {
                if (segment.start == node) links.Add(new Link(segment, true));
                if (segment.end == node) links.Add(new Link(segment, false));
            }
            return links;
        }

        void Load()
        {
            if (loaded || !data) return;
            loaded = true;
            segments.Clear();
            stops.Clear();

            var parsed = JsonUtility.FromJson<NetworkData>(data.text);
            foreach (var item in parsed.segments)
                segments.Add(new Segment(item.name, item.start, item.end, item.points));

            // A stop lies on the segment whose line passes closest to it.
            foreach (var item in parsed.stops)
            {
                Segment nearest = null;
                float distance = 0f, smallest = float.MaxValue;
                foreach (var segment in segments)
                {
                    float at = segment.NearestDistance(item.position, out float gap);
                    if (gap >= smallest) continue;
                    smallest = gap;
                    nearest = segment;
                    distance = at;
                }
                if (nearest != null) stops.Add(new Stop(item.name, nearest, distance));
            }
        }

        // The line of every segment, and a ball at every stop, while this object is selected.
        void OnDrawGizmosSelected()
        {
            foreach (var segment in Segments)
            {
                Gizmos.color = Color.green;
                for (int i = 1; i < segment.Count; i++)
                    Gizmos.DrawLine(segment.Point(i - 1) + Vector3.up * 0.3f, segment.Point(i) + Vector3.up * 0.3f);
            }
            Gizmos.color = Color.yellow;
            foreach (var stop in Stops)
                Gizmos.DrawSphere(stop.segment.PointAt(stop.distance) + Vector3.up * 0.6f, 0.4f);
        }
    }
}

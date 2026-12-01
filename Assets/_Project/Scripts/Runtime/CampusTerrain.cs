using System;
using System.Collections.Generic;
using System.Linq;
using SmashKarts.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmashKarts.Runtime
{
    public sealed class CampusTerrain : IArenaTerrain
    {
        private const int GroundLayer = 29;
        private const int SolidLayer = 30;
        private const int GroundMask = 1 << GroundLayer;
        private const int SolidMask = 1 << SolidLayer;
        public const int GeometryMask = GroundMask | SolidMask;
        private const float KartProbeHeight = 0.76f;
        private readonly Vector3[] _waypoints;
        private readonly float[,] _distances;
        private readonly int[,] _next;

        private CampusTerrain(Vector3[] waypoints)
        {
            _waypoints = waypoints;
            int count = waypoints.Length;
            _distances = new float[count, count];
            _next = new int[count, count];
            for (int i = 0; i < count; i++)
            {
                _distances[i, i] = 0f;
                _next[i, i] = i;
                for (int j = i + 1; j < count; j++)
                {
                    float distance = Vector3.Distance(waypoints[i], waypoints[j]);
                    bool linked = distance <= 13f && CanDriveBetween(waypoints[i], waypoints[j], 0.84f);
                    _distances[i, j] = _distances[j, i] = linked ? distance : float.PositiveInfinity;
                    _next[i, j] = linked ? j : -1;
                    _next[j, i] = linked ? i : -1;
                }
            }
            for (int k = 0; k < count; k++)
                for (int i = 0; i < count; i++)
                    for (int j = 0; j < count; j++)
                    {
                        float via = _distances[i, k] + _distances[k, j];
                        if (via >= _distances[i, j]) continue;
                        _distances[i, j] = via;
                        _next[i, j] = _next[i, k];
                    }
        }

        public static ArenaLayout Build(Transform parent)
        {
            var visuals = Resources.Load<GameObject>("Riphah/Map/ExpandedCampus");
            var collision = Resources.Load<GameObject>("Riphah/Map/CampusCollision");
            if (visuals == null || collision == null) return null;

            var art = UnityEngine.Object.Instantiate(visuals, parent, false);
            art.name = "Expanded Campus Visuals";
            foreach (var renderer in art.GetComponentsInChildren<MeshRenderer>())
            {
                var bounds = renderer.bounds;
                if (bounds.max.y <= 0.45f && Mathf.Max(bounds.size.x, bounds.size.z) > 12)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var geometry = UnityEngine.Object.Instantiate(collision, parent, false);
            geometry.name = "Campus Drive Surfaces and Barriers";
            foreach (var filter in geometry.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                var part = filter.gameObject;
                part.layer = part.name.StartsWith("Ground_", StringComparison.Ordinal) ? GroundLayer : SolidLayer;
                var renderer = part.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.enabled = false;
                part.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
            Physics.SyncTransforms();

            var markers = geometry.GetComponentsInChildren<Transform>();
            var graph = new CampusTerrain(Markers(markers, "Route_").Select(t => t.position).ToArray());
            var spawns = Markers(markers, "Spawn_").Select(t =>
            {
                var p = t.position;
                var heading = t.Find("Heading");
                var dir = heading != null ? heading.position - p : Vector3.forward;
                return new double[] { p.x, p.z, Math.Atan2(dir.x, dir.z), graph.GroundHeight(p.x, p.z, p.y + 0.65) };
            }).ToArray();
            var loot = Markers(markers, "Loot_").Select(t =>
            {
                var p = t.position;
                return new double[] { p.x, p.z, graph.GroundHeight(p.x, p.z, p.y + 0.30) };
            }).ToArray();
            if (spawns.Length == 0 || loot.Length == 0)
            {
                Debug.LogError("Campus collision import is missing spawn or loot markers.");
                art.SetActive(false);
                geometry.SetActive(false);
                UnityEngine.Object.Destroy(art);
                UnityEngine.Object.Destroy(geometry);
                return null;
            }
            return new ArenaLayout
            {
                Name = "Riphah Campus",
                HalfX = 114.9,
                HalfZ = 74.4,
                Obstacles = Array.Empty<Obstacle>(),
                Spawns = spawns,
                BoxPositions = loot,
                Terrain = graph
            };
        }

        private static IEnumerable<Transform> Markers(Transform[] transforms, string prefix)
            => transforms.Where(t => t.name.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(t => t.name, StringComparer.Ordinal);

        public double GroundHeight(double x, double z, double ceiling)
        {
            var start = new Vector3((float)x, (float)ceiling, (float)z);
            return Physics.Raycast(start, Vector3.down, out var hit, Mathf.Max(0.1f, start.y + 2.0f),
                GroundMask, QueryTriggerInteraction.Ignore) ? hit.point.y : -0.09;
        }

        public bool Blocked(double x, double y, double z, double radius)
        {
            float r = radius > 0 ? Mathf.Min(1.1f, (float)radius * 0.86f) : 0.13f;
            var center = new Vector3((float)x, (float)y + (radius > 0 ? KartProbeHeight : 0), (float)z);
            return Physics.CheckSphere(center, r, SolidMask, QueryTriggerInteraction.Ignore);
        }

        public bool SegmentBlocked(double ax, double ay, double az, double bx, double by, double bz)
            => Physics.Linecast(Coord.ToUnity(ax, ay, az), Coord.ToUnity(bx, by, bz), GeometryMask,
                QueryTriggerInteraction.Ignore);

        private bool CanDriveBetween(Vector3 from, Vector3 to, float radius)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 0.85f));
            double elevation = from.y;
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)steps);
                var next = GroundHeight(p.x, p.z, elevation + 0.46);
                if (Math.Abs(next - elevation) > 0.52 || Blocked(p.x, next, p.z, radius)) return false;
                elevation = next;
            }
            return Math.Abs(elevation - to.y) < 0.47;
        }

        private int NearestWaypoint(Vector3 point)
        {
            int best = -1;
            float bestCost = 24 * 24;
            for (int i = 0; i < _waypoints.Length; i++)
            {
                float cost = (_waypoints[i] - point).sqrMagnitude;
                if (cost >= bestCost || !CanDriveBetween(point, _waypoints[i], 0.75f)) continue;
                bestCost = cost;
                best = i;
            }
            return best;
        }

        public (double x, double z) Waypoint(double x, double y, double z, double targetX, double targetY, double targetZ)
        {
            var from = Coord.ToUnity(x, y, z);
            var to = Coord.ToUnity(targetX, targetY, targetZ);
            if ((from - to).sqrMagnitude < 26 * 26 && CanDriveBetween(from, to, 0.84f)) return (targetX, targetZ);
            int start = NearestWaypoint(from);
            int end = NearestWaypoint(to);
            if (start < 0 || end < 0 || _next[start, end] < 0) return (targetX, targetZ);
            var next = _waypoints[start];
            if ((next - from).sqrMagnitude < 3.1f * 3.1f)
            {
                if (start == end) return (targetX, targetZ);
                next = _waypoints[_next[start, end]];
            }
            return (next.x, next.z);
        }
    }
}

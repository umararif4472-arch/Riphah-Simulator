// Builds the Riphah University courtyard (inside the gate, in front of the main
// building) procedurally, from the numbers in ArenaLayout.Campus, in the same
// "no imported art" style as ArenaBuilder.
//
// Optional: if a prefab named "RiphahCampus" exists under any Resources folder
// (Assets/_Project/Resources/RiphahCampus.fbx, say), it is shown instead of the
// procedural scenery and lined up with ModelPosition / ModelEulerY /
// ModelScale below. Press F2 in a match to toggle an outline of the game
// boundary and obstacles, to check the model against the real collision.
// See docs/CAMPUS.md.
using System.Collections.Generic;
using UnityEngine;
using SmashKarts.Core;

namespace SmashKarts.Runtime
{
    public static class CampusBuilder
    {
        // Alignment of an optional imported model (Resources/RiphahCampus).
        public static Vector3 ModelPosition = Vector3.zero;
        public static float ModelEulerY = 0f;
        public static float ModelScale = 1f;

        public static void Build(Transform root, ArenaLayout layout)
        {
            float hx = (float)layout.HalfX, hz = (float)layout.HalfZ;

            var model = Resources.Load<GameObject>("RiphahCampus");
            if (model != null)
            {
                var inst = Object.Instantiate(model, root);
                inst.name = "RiphahCampusModel";
                inst.transform.localPosition = ModelPosition;
                inst.transform.localRotation = Quaternion.Euler(0, ModelEulerY, 0);
                inst.transform.localScale = Vector3.one * ModelScale;
                // Karts are driven by the simulation, not Unity physics; model colliders only get in the way.
                foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            }
            else
            {
                BuildScenery(root, hx, hz);
            }

            // Always the same obstacles as the simulation, so what you see is
            // what you hit. With an imported model they are invisible outlines.
            BuildObstacles(root, layout, visible: model == null);
            var outline = new GameObject("CampusOutline");
            outline.transform.SetParent(root, false);
            BuildOutline(outline.transform, layout);
            outline.SetActive(false);
            root.gameObject.AddComponent<CampusOutlineKey>().Target = outline;
        }

        // ------------------------------------------------------------------
        private static void BuildScenery(Transform root, float hx, float hz)
        {
            // Ground: grey surroundings, dark paved courtyard, brown edge path.
            Coord.Box(root, 300, 0.7f, 300, 0, -0.7f, 0, "#9aa3a8");
            Coord.Box(root, hx * 2 + 2, 0.45f, hz * 2 + 2, 0, -0.18f, 0, "#454a50");
            float e = 1.6f; // edge path width
            Coord.Box(root, hx * 2, 0.03f, e, 0, 0.065f, -hz + e / 2, "#8d6b4a");
            Coord.Box(root, hx * 2, 0.03f, e, 0, 0.065f, hz - e / 2, "#8d6b4a");
            Coord.Box(root, e, 0.03f, hz * 2, -hx + e / 2, 0.065f, 0, "#8d6b4a");
            Coord.Box(root, e, 0.03f, hz * 2, hx - e / 2, 0.065f, 0, "#8d6b4a");
            // Dashed centre line down the main road (between the two lawns).
            for (float z = -19; z <= 19; z += 6)
                Coord.Box(root, 0.25f, 0.02f, 3f, -4, 0.09f, z, "#d9d6c6");

            BuildWalls(root, hx, hz);
            BuildGate(root, hz);
            BuildMainBuilding(root, hz);
            BuildLampsAndTrees(root, hx);
            BuildSkyline(root);
        }

        private static void BuildWalls(Transform root, float hx, float hz)
        {
            const string wall = "#c9ad82", post = "#b79a6c";
            const float h = 2.4f, t = 1f;
            // West and east walls.
            foreach (float side in new[] { -1f, 1f })
            {
                Coord.Box(root, t, h, hz * 2 + 2 * t, side * (hx + t / 2), h / 2, 0, wall);
                for (float z = -hz; z <= hz; z += 11)
                    Coord.Box(root, 1.5f, h + 0.6f, 1.5f, side * (hx + t / 2), (h + 0.6f) / 2, z, post);
            }
            // South (gate) wall: two runs either side of the 14-wide gate.
            // North wall: two runs either side of the main building (|x| < 24).
            BuildWallRun(root, -hx - t, -7.5f, -hz - t / 2, wall, post, h, t);
            BuildWallRun(root, 7.5f, hx + t, -hz - t / 2, wall, post, h, t);
            BuildWallRun(root, -hx - t, -24f, hz + t / 2, wall, post, h, t);
            BuildWallRun(root, 24f, hx + t, hz + t / 2, wall, post, h, t);
        }

        private static void BuildWallRun(Transform root, float x0, float x1, float z, string wall, string post, float h, float t)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2;
            Coord.Box(root, w, h, t, cx, h / 2, z, wall);
            int posts = Mathf.Max(2, Mathf.RoundToInt(w / 10f) + 1);
            for (int i = 0; i < posts; i++)
                Coord.Box(root, 1.5f, h + 0.6f, 1.5f, x0 + w * i / (posts - 1), (h + 0.6f) / 2, z, post);
        }

        private static void BuildGate(Transform root, float hz)
        {
            const string stone = "#d1b88c", trim = "#b79a6c";
            float z = -hz - 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                Coord.Box(root, 3.6f, 8f, 2.8f, side * 8.8f, 4f, z, stone);
                Coord.Box(root, 4.2f, 0.5f, 3.4f, side * 8.8f, 8.25f, z, trim);
                Coord.Box(root, 0.9f, 2.2f, 0.12f, side * 8.8f, 4.2f, z + 1.45f, "#2f6fb8"); // window on inner face
            }
            Coord.Box(root, 21f, 2.4f, 2.8f, 0, 6.6f, z, stone);       // arch beam
            Coord.Box(root, 21.6f, 0.4f, 3.2f, 0, 7.95f, z, trim);
            ArenaBuilder.AddLabel(root, new Vector3(0, 6.9f, z + 1.6f), "RIPHAH INTERNATIONAL UNIVERSITY", "#3b3326", 21f);
            ArenaBuilder.AddLabel(root, new Vector3(0, 5.7f, z + 1.6f), "SAHIWAL", "#3b3326", 6f);
        }

        private static void BuildMainBuilding(Transform root, float hz)
        {
            const string brick = "#9a4a38", roof = "#6b3a2e", cream = "#e6dfc9", glass = "#6aa0d8";
            float front = hz + 1.0f;               // building face, just behind the north wall line
            const float h = 11f, depth = 12f;
            Coord.Box(root, 48, h, depth, 0, h / 2, front + depth / 2, brick);
            Coord.Box(root, 49, 0.6f, depth + 1, 0, h + 0.3f, front + depth / 2, roof);
            // Window grid on both wings.
            foreach (float side in new[] { -1f, 1f })
                for (int c = 0; c < 6; c++)
                    for (int r = 0; r < 3; r++)
                    {
                        float x = side * (11f + c * 2.4f), y = 2.6f + r * 3.0f;
                        Coord.Box(root, 1.2f, 1.8f, 0.2f, x, y, front - 0.05f, glass);
                        Coord.Box(root, 1.5f, 0.2f, 0.25f, x, y + 1.0f, front - 0.05f, cream); // lintel
                    }
            // Central portico: block, six columns, entablature, gable roof, steps, door.
            Coord.Box(root, 17, 11.5f, 4, 0, 5.75f, front + 1f, cream);
            for (int i = 0; i < 6; i++)
            {
                float x = -6.25f + i * 2.5f;
                Coord.Primitive(PrimitiveType.Cylinder, new Vector3(x, 4.8f, front - 0.9f), new Vector3(1f, 9.5f, 1f), "#f0ead6", root);
            }
            Coord.Box(root, 18f, 1.6f, 3.2f, 0, 10.3f, front + 0.5f, cream);
            ArenaBuilder.AddLabel(root, new Vector3(0, 10.3f, front - 1.6f), "RIPHAH INTERNATIONAL UNIVERSITY", "#3b3326", 17f);
            Gable(root, 18.4f, 3.2f, 3.4f, new Vector3(0, 11.1f, front + 0.5f), cream);
            Coord.Box(root, 2.6f, 4f, 0.2f, 0, 2.05f, front - 0.95f, "#3b2a20");
            foreach (float x in new[] { -4.2f, 4.2f })
                Coord.Box(root, 1.2f, 3f, 0.2f, x, 2.6f, front - 0.95f, glass);
            Coord.Box(root, 15f, 0.25f, 0.8f, 0, 0.13f, front - 1.5f, "#d8cfc0");
        }

        private static void BuildLampsAndTrees(Transform root, float hx)
        {
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { -13f, 0f, 13f })
                {
                    Coord.Primitive(PrimitiveType.Cylinder, new Vector3(side * (hx - 0.6f), 3f, z), new Vector3(0.3f, 6f, 0.3f), "#33434f", root);
                    Coord.Box(root, 0.8f, 0.4f, 0.8f, side * (hx - 0.6f), 6.1f, z, "#fff3c4");
                }
            // Trees on the lawns (decoration only: lawns are already solid).
            foreach (var p in new[] { (-18f, -6f), (-18f, 8f), (8f, 1f), (14f, -6f), (14f, 8f), (20f, 1f) })
            {
                Coord.Primitive(PrimitiveType.Cylinder, new Vector3(p.Item1, 1.8f, p.Item2), new Vector3(0.6f, 3f, 0.6f), "#6f5945", root);
                Coord.Cone(root, new Vector3(p.Item1, 4.6f, p.Item2), 2.4f, 4.4f, "#2f6b3a");
                Coord.Cone(root, new Vector3(p.Item1, 6.4f, p.Item2), 1.7f, 3.2f, "#3a7c45");
            }
        }

        private static void BuildSkyline(Transform root)
        {
            // Low, pale blocks outside the walls so the courtyard has some context.
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2, r = 75 + (i % 3) * 14;
                float w = 12 + (i % 4) * 4, d = 10 + (i % 3) * 5, h = 8 + (i % 5) * 4;
                Coord.Box(root, w, h, d, Mathf.Sin(a) * r * 1.2f, h / 2 - 0.3f, Mathf.Cos(a) * r, i % 2 == 0 ? "#c9c4b8" : "#b4b9bd");
            }
        }

        // ------------------------------------------------------------------
        private static void BuildObstacles(Transform root, ArenaLayout layout, bool visible)
        {
            if (!visible) return;
            foreach (var o in layout.Obstacles)
            {
                float w = (float)o.W, d = (float)o.D, h = (float)o.H, x = (float)o.X, z = (float)o.Z;
                if (o.Tag == "lawn")
                {
                    Coord.Box(root, w, h, d, x, h / 2, z, "#9a7752");               // brick kerb
                    Coord.Box(root, w - 1.4f, 0.05f, d - 1.4f, x, h + 0.02f, z, "#2c6b35"); // grass
                }
                else if (o.Tag == "bench")
                {
                    Coord.Box(root, w, h, d, x, h / 2, z, "#a8773f");
                    Coord.Box(root, w + 0.2f, 0.12f, d + 0.2f, x, h, z, "#7a5329");
                }
                else Coord.Box(root, w, h, d, x, h / 2, z, "#8a8f98");
            }
        }

        private static void BuildOutline(Transform parent, ArenaLayout layout)
        {
            const string hex = "#ff2fd0";
            float hx = (float)layout.HalfX, hz = (float)layout.HalfZ, t = 0.15f, y = 0.5f;
            Coord.Box(parent, hx * 2, 1, t, 0, y, -hz, hex);
            Coord.Box(parent, hx * 2, 1, t, 0, y, hz, hex);
            Coord.Box(parent, t, 1, hz * 2, -hx, y, 0, hex);
            Coord.Box(parent, t, 1, hz * 2, hx, y, 0, hex);
            foreach (var o in layout.Obstacles)
            {
                float h = Mathf.Max((float)o.H, 0.4f);
                var b = Coord.Box(parent, (float)o.W, h, (float)o.D, (float)o.X, h / 2, (float)o.Z, hex);
                var r = b.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = Coord.TransparentMaterial(hex, 0.35f);
            }
        }

        // Triangular prism (gable end) with flat shading, double-sided.
        private static void Gable(Transform parent, float width, float height, float depth, Vector3 pos, string hex)
        {
            float x = width / 2, z = depth / 2;
            var a = new Vector3(-x, 0, -z); var b = new Vector3(x, 0, -z); var c = new Vector3(0, height, -z);
            var d = new Vector3(-x, 0, z); var e = new Vector3(x, 0, z); var f = new Vector3(0, height, z);
            var tris = new[]
            {
                (a, b, c), (d, f, e),                  // end triangles
                (a, c, f), (a, f, d),                  // left slope
                (b, e, f), (b, f, c),                  // right slope
                (a, d, e), (a, e, b),                  // underside
            };
            var verts = new List<Vector3>(); var idx = new List<int>();
            foreach (var (p, q, r) in tris)
            {
                int i = verts.Count;
                verts.AddRange(new[] { p, q, r, r, q, p }); // second copy has reversed winding
                idx.AddRange(new[] { i, i + 1, i + 2, i + 3, i + 4, i + 5 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            var go = new GameObject("Gable");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Coord.LitMaterial(hex);
        }
    }

    // F2 toggles the collision outline (game boundary + obstacles). Lives on the
    // always-active campus root, because an inactive outline cannot run Update.
    public sealed class CampusOutlineKey : MonoBehaviour
    {
        public GameObject Target;
        private void Update()
        {
            if (Target != null && UnityEngine.Input.GetKeyDown(KeyCode.F2)) Target.SetActive(!Target.activeSelf);
        }
    }
}

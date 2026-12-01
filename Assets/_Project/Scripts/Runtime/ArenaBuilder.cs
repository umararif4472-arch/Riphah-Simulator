// Procedural arena, ported from renderer.ts makeWorld().
// Colours, sizes, and positions are copied from the source; the ramp is the
// same triangle quad as in three.js, built as a Unity Mesh.
using UnityEngine;
using SmashKarts.Core;
using System.Collections.Generic;

namespace SmashKarts.Runtime
{
    public sealed class ArenaBuilder : MonoBehaviour
    {
        public List<GameObject> LootBoxes = new();

        // Everything Build / BuildCampus creates, so the arena can be swapped
        // when a match starts on a different layout.
        private readonly List<GameObject> _owned = new();
        private Light _fill;

        public void Clear()
        {
            foreach (var go in _owned)
                if (go != null) { go.SetActive(false); Destroy(go); }
            _owned.Clear();
            if (_fill != null)
            {
                _fill.gameObject.SetActive(false);
                Destroy(_fill.gameObject);
            }
            _fill = null;
            LootBoxes.Clear();
        }

        public ArenaLayout BuildCampus()
        {
            Clear();

            // Daytime sky and light for the campus.
            RenderSettings.fog = true;
            RenderSettings.fogColor = Coord.Hex("#cfe2ee");
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 220f;
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = Coord.Hex("#9fcbe8");
            }
            BuildFill("#dbe9ff", 0.55f);
            RenderSettings.ambientLight = Coord.Hex("#8a8f98");

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            _owned.Add(sun.gameObject);
            sun.type = LightType.Directional;
            sun.color = Coord.Hex("#fff1d6");
            sun.intensity = 1.75f;
            sun.transform.position = new Vector3(-35, 60, -20);
            sun.transform.LookAt(Vector3.zero);
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.18f;
            sun.shadowNormalBias = 0.34f;

            var root = new GameObject("Campus").transform;
            root.SetParent(transform, false);
            _owned.Add(root.gameObject);
            var layout = CampusTerrain.Build(root);
            if (layout == null)
            {
                layout = ArenaLayout.Campus;
                CampusBuilder.Build(root, layout);
            }
            BuildLootBoxes(root, layout.BoxPositions, false);
            return layout;
        }

        public void Build()
        {
            Clear();
            GameConstants.RampsEnabled = true; // classic arena has its ramps (a campus match turns them off)
            // Sky / fog / lights — renderer.ts: background #dcaf89, fog #d5ae91 100-225,
            // hemisphere #c8e5ff/#735543 2.3, sun #ffdfae 3.4 at (-30,60,-25).
            RenderSettings.fog = true;
            RenderSettings.fogColor = Coord.Hex("#d5ae91");
            RenderSettings.fogStartDistance = 100f;
            RenderSettings.fogEndDistance = 225f;
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = Coord.Hex("#dcaf89");
            }

            BuildFill("#c8e5ff", 1.2f);
            RenderSettings.ambientLight = Coord.Hex("#735543");

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            _owned.Add(sun.gameObject);
            sun.type = LightType.Directional;
            sun.color = Coord.Hex("#ffdfae");
            sun.intensity = 3.4f;
            sun.transform.position = new Vector3(-30, 60, -25);
            sun.transform.LookAt(Vector3.zero);
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = -0.0005f;
            sun.shadowNormalBias = 0.06f;

            var root = new GameObject("Arena").transform;
            root.SetParent(transform, false);
            _owned.Add(root.gameObject);
            Coord.Box(root, 400, 0.7f, 400, 0, -1.1f, 0, "#b88762");
            Coord.Box(root, 98, 1, 82, 0, -0.45f, 0, "#37404a");
            Coord.Box(root, 92, 0.14f, 76, 0, 0.02f, 0, "#5e6770");
            for (float z = -31; z <= 31; z += 62)
                for (float x = -42; x < 44; x += 7)
                    Coord.Box(root, 3.5f, 0.02f, 0.24f, x, 0.11f, z, "#c4c1a7");
            for (float x = -40; x <= 40; x += 80)
                for (float z = -26; z < 29; z += 7)
                    Coord.Box(root, 0.24f, 0.02f, 3.5f, x, 0.11f, z, "#c4c1a7");

            // Central raised crossing + ramps.
            Coord.Box(root, 15, 3, 12, 0, 1.5f, 0, "#444f5a");
            Coord.Box(root, 15, 0.05f, 12, 0, 3.02f, 0, "#6c7680");
            foreach (float side in new[] { -1f, 1f }) BuildRamp(root, side);

            // Border walls, alternating colours.
            for (float x = -46; x <= 46; x += 4)
                foreach (float z in new[] { -39f, 39f })
                    Coord.Box(root, 3.85f, 1.4f, 1, x, 0.7f, z, Mathf.RoundToInt(x / 4) % 2 == 0 ? "#e8ca64" : "#343c45");
            for (float z = -35; z <= 35; z += 4)
                foreach (float x in new[] { -47f, 47f })
                    Coord.Box(root, 1, 1.4f, 3.85f, x, 0.7f, z, Mathf.RoundToInt(z / 4) % 2 == 0 ? "#e8ca64" : "#343c45");

            // Obstacles from GameRoom.Obstacles.
            foreach (var o in GameRoom.Obstacles)
            {
                string col = o.X * o.Z > 0 ? "#b7674a" : "#5f8e91";
                Coord.Box(root, (float)o.W, (float)o.H, (float)o.D, (float)o.X, (float)o.H / 2, (float)o.Z, col);
                Coord.Box(root, (float)o.W + 0.2f, 0.18f, (float)o.D + 0.2f, (float)o.X, (float)o.H, (float)o.Z, "#263c46");
                AddLabel(root, new Vector3((float)o.X, (float)o.H + 0.75f, (float)o.Z), o.X * o.Z > 0 ? "ARENA 01" : "SMASH", o.X * o.Z > 0 ? "#ffe6b3" : "#b9fcfc", 4f);
            }

            // Corner lamps, SUNSET CIRCUIT board, distant cones, trees.
            foreach (var (x, z) in new[] { (-48f, -40f), (48f, 40f), (48f, -40f), (-48f, 40f) })
            {
                var cyl = Coord.Primitive(PrimitiveType.Cylinder, new Vector3(x, 7, z), new Vector3(0.44f, 14, 0.8f), "#33434f", root);
                _ = cyl;
                Coord.Box(root, 4, 1, 1, x, 14, z, "#e9e4bb");
            }
            AddLabel(root, new Vector3(0, 12, -45), "SUNSET CIRCUIT", "#d7fa52", 29f);
            for (int i = 0; i < 18; i++)
            {
                float a = (i / 18f) * Mathf.PI * 2, r = 90 + (i % 3) * 8, h = 12 + (i % 5) * 6;
                var cone = Coord.Cone(root, new Vector3(Mathf.Sin(a) * r, h / 2 - 1, Mathf.Cos(a) * r), 13 + (i % 4) * 3, h, i % 2 == 1 ? "#aa7c61" : "#c0926f");
                cone.transform.rotation = Quaternion.Euler(0, i, 0);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = (i * Mathf.PI) / 8, x = Mathf.Sin(a) * 62, z = Mathf.Cos(a) * 54;
                Coord.Primitive(PrimitiveType.Cylinder, new Vector3(x, 2, z), new Vector3(0.8f, 5, 1.4f), "#6f5945", root);
                for (int j = 0; j < 4; j++)
                    Coord.Cone(root, new Vector3(x + Mathf.Sin(j * 1.57f) * 1.7f, 4.7f, z + Mathf.Cos(j * 1.57f) * 1.7f), 1.8f, 5, "#687757");
            }

            BuildLootBoxes(root, GameRoom.BoxPositions);
        }

        private void BuildFill(string color, float intensity)
        {
            _fill = new GameObject("Fill Light").AddComponent<Light>();
            _fill.transform.SetParent(transform, false);
            _fill.transform.localRotation = Quaternion.Euler(43, 155, 0);
            _fill.type = LightType.Directional;
            _fill.color = Coord.Hex(color);
            _fill.intensity = intensity;
        }

        private void BuildLootBoxes(Transform root, double[][] positions, bool classic = true)
        {
            // One per box position, in source order (GameManager syncs by index).
            foreach (var bp in positions)
            {
                var g = new GameObject("LootBox");
                g.transform.SetParent(root, false);
                double height = bp.Length > 2 ? bp[2] : classic ? GameConstants.ClassicGroundHeight(bp[0], bp[1]) : 0;
                g.transform.position = Coord.ToUnity(bp[0], height + 0.53, bp[1]);
                if (GameArt.Spawn("mystery_box", g.transform, false) == null)
                {
                    Coord.Box(g.transform, 1.65f, 1.65f, 1.65f, 0, 0.825f, 0, "#bacf46");
                    AddLabel(g.transform, new Vector3(0, 0.875f, 0), "?", "#fffaca", 1.35f);
                }
                LootBoxes.Add(g);
            }
        }

        private void BuildRamp(Transform root, float side)
        {
            // renderer.ts ramp vertices, in TS (x, y, z) order, used unchanged here
            // because gameplay XZ is mapped identity (see Coord.cs).
            // The two triangles wind one way for side = +1 and the other way
            // for side = -1, so one ramp was back-face culled (invisible from
            // above). Emit both faces from separate vertices so lighting is
            // correct on either side regardless of winding.
            var quad = new[]
            {
                new Vector3(-7.5f, 0, 19 * side), new Vector3(7.5f, 0, 19 * side), new Vector3(-7.5f, 3, 6 * side),
                new Vector3(7.5f, 0, 19 * side), new Vector3(7.5f, 3, 6 * side), new Vector3(-7.5f, 3, 6 * side),
            };
            var verts = new Vector3[12];
            for (int i = 0; i < 6; i++) { verts[i] = quad[i]; verts[6 + i] = quad[i]; }
            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 8, 7, 6, 11, 10, 9 };
            mesh.RecalculateNormals();
            var go = new GameObject("Ramp");
            go.transform.SetParent(root, false);
            var filter = go.AddComponent<MeshFilter>(); filter.mesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = Coord.LitMaterial("#737c85");
        }

        public static void AddLabel(Transform parent, Vector3 pos, string text, string hex, float scaleX)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            Coord.StyleTextMesh(tm);
            go.AddComponent<BillboardLabel>();
            tm.text = text;
            tm.color = Coord.Hex(hex);
            tm.fontSize = 48;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.25f * scaleX / 4f;
            // BillboardLabel keeps the text facing the camera.
        }
    }
}

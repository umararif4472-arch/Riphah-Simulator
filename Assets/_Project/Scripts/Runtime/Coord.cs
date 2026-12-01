// Coordinate mapping for this game, verified against renderer.ts, NOT the
// generic three.js -> Unity mirror rule.
// TS movement: dx = sin(angle) * speed * dt, dz = cos(angle) * speed * dt.
// three.js kart rotation.y = angle, and its +Z forward is (sin angle, cos angle).
// Unity rotation Y (degrees) gives the same +Z forward: (sin angle, cos angle).
// Therefore: Unity position = (x, y, z) unchanged, rotation Y = angle in degrees.
// Mirroring Z here would flip steering. Do not apply FromThree.Position to
// gameplay positions in this game; that helper is only for raw three.js mesh
// data, which this game does not use (all geometry is procedural).
using UnityEngine;
using SmashKarts.Core;

namespace SmashKarts.Runtime
{
    public static class Coord
    {
        public static Vector3 ToUnity(double x, double y, double z)
            => new Vector3((float)x, (float)y, (float)z);

        public static Vector3 ToUnity(Player p) => ToUnity(p.X, p.Y, p.Z);
        public static Vector3 ToUnity(Projectile q) => ToUnity(q.X, q.Y, q.Z);

        public static Quaternion RotationY(double angleRad)
            => Quaternion.Euler(0f, (float)(angleRad * Mathf.Rad2Deg), 0f);

        public static Vector3 Forward(double angleRad)
            => new Vector3((float)System.Math.Sin(angleRad), 0f, (float)System.Math.Cos(angleRad));

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var c)) { c.a = alpha; return c; }
            return Color.white;
        }

        // Materials are cached per (colour, metallic, emissive) so the arena and
        // karts share a handful of Material objects instead of hundreds of
        // per-primitive instances (fewer draw calls, no Material leaks).
        private static readonly System.Collections.Generic.Dictionary<string, Material> MaterialCache =
            new System.Collections.Generic.Dictionary<string, Material>();
        private static Shader _litShader;

        // Shader.Find only works in a player build if the shader is included
        // in the build. Standard and URP/Lit are listed under
        // ProjectSettings/GraphicsSettings > Always Included Shaders.
        private static Shader ResolveLitShader()
        {
            if (_litShader != null) return _litShader;
            bool srp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            _litShader = srp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            if (_litShader == null) _litShader = Shader.Find("Sprites/Default");
            if (_litShader == null) Debug.LogError("Coord: no usable lit shader found. Check Always Included Shaders.");
            return _litShader;
        }

        public static Material LitMaterial(string hex, float metallic = 0.05f, bool emissive = false)
        {
            string key = hex + "|" + metallic.ToString("0.###") + "|" + (emissive ? "e" : "n");
            if (MaterialCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var made = CreateLitMaterial(hex, metallic, emissive);
            MaterialCache[key] = made;
            return made;
        }

        private static Material CreateLitMaterial(string hex, float metallic, bool emissive)
        {
            // The shader follows the active pipeline: Standard when no SRP
            // asset is assigned (URP/Lit would render magenta there), and
            // URP/Lit once a URP pipeline asset is assigned in
            // Project Settings > Graphics. See ResolveLitShader.
            var mat = new Material(ResolveLitShader());
            mat.name = "Lit " + hex;
            var col = Hex(hex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (emissive && mat.HasProperty("_EmissionColor")) { mat.SetColor("_EmissionColor", col); mat.EnableKeyword("_EMISSION"); }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.6f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.6f);
            return mat;
        }

        // Alpha-blended material for the shield / ice shells. Returns a new,
        // unshared instance because callers change its colour at runtime.
        // An opaque material ignores the alpha channel, which made these
        // shells solid and hid the kart.
        public static Material TransparentMaterial(string hex, float alpha)
        {
            var mat = new Material(ResolveLitShader());
            mat.name = "Transparent " + hex;
            var col = Hex(hex, alpha);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Surface"))
            {
                // Universal Render Pipeline/Lit
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetShaderPassEnabled("ShadowCaster", false);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else if (mat.HasProperty("_Mode"))
            {
                // Built-in Standard shader, "Fade/Transparent" mode.
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return mat;
        }

        // TextMesh created from code has no font or font material set up, so
        // give it Unity's built-in font explicitly (works in player builds).
        public static void StyleTextMesh(TextMesh tm)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) return;
            tm.font = font;
            var mr = tm.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = font.material;
        }

        public static GameObject Primitive(PrimitiveType type, Vector3 pos, Vector3 scale, string hex, Transform parent = null)
        {
            // Unity cylinder primitive: 2 units high, 1 unit diameter (Unity Manual,
            // Primitive Objects). Callers pass scale as (diameter, height, diameter),
            // so divide the Y scale by 2 for cylinders only. Cube is 1x1x1 and
            // sphere diameter is 1, so those need no adjustment.
            if (type == PrimitiveType.Cylinder) scale = new Vector3(scale.x, scale.y / 2f, scale.z);
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = LitMaterial(hex);
            return go;
        }

        public static GameObject Box(Transform parent, float w, float h, float d, float x, float y, float z, string hex)
            => Primitive(PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, d), hex, parent);

        // Cone primitive (not in PrimitiveType on all Unity versions): a simple
        // procedural cone mesh, centred at its position, height along Y.
        public static GameObject Cone(Transform parent, Vector3 pos, float radius, float height, string hex, int segments = 8)
        {
            var go = new GameObject("Cone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var verts = new System.Collections.Generic.List<Vector3> { new Vector3(0, height / 2, 0) };
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2;
                verts.Add(new Vector3(Mathf.Sin(a) * radius, -height / 2, Mathf.Cos(a) * radius));
            }
            for (int i = 0; i < segments; i++)
                tris.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % segments });
            var mesh = new Mesh();
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            var filter = go.AddComponent<MeshFilter>(); filter.mesh = mesh;
            var rend = go.AddComponent<MeshRenderer>(); rend.sharedMaterial = LitMaterial(hex);
            return go;
        }
    }
}

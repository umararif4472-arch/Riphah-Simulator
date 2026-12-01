// Kart visual, ported from renderer.ts makeKart().
// Dimensions/colours follow the source; wheels, shield, ice, spikes, and
// weapon barrel are the same objects the source toggles.
using UnityEngine;
using SmashKarts.Core;
using System.Collections.Generic;

namespace SmashKarts.Runtime
{
    public sealed class KartView : MonoBehaviour
    {
        public string PlayerId;
        public GameObject Body;
        public List<GameObject> Wheels = new();
        public GameObject Shield, Ice, Spikes, WeaponMount, LabelObj;
        private WeaponKind? _lastWeapon;
        private TextMesh _label;
        private Material _shieldMat;
        private Material _iceMat;
        private bool _shieldBlue;
        private GameObject _star;
        private GameObject _mountedArt;
        private Transform _rotor;
        private Transform _authoredKart;
        private Transform _utilitySocket;
        private Quaternion _kartRest, _bodyRest;
        private Vector3 _bodyOrigin;
        private float _terrainPitch;

        public static KartView Create(Player p)
        {
            var go = new GameObject($"Kart_{p.Id}");
            var view = go.AddComponent<KartView>();
            view.PlayerId = p.Id;
            string col = GameConstants.Colors[p.Color];
            var model = GameArt.Spawn(GameArt.KartKey(p.Color), go.transform);
            var t = model != null ? GameArt.Find(model.transform, "Body") : null;
            if (t == null)
            {
                t = new GameObject("Body").transform;
                t.SetParent(go.transform, false);
            Coord.Box(t, 2.0f, 0.32f, 3.1f, 0, 0.56f, 0, "#212a35");
            Coord.Box(t, 1.8f, 0.46f, 2.6f, 0, 0.83f, 0.2f, col);
            Coord.Box(t, 1.35f, 0.3f, 1, 0, 1.08f, 1, col);
            Coord.Box(t, 0.25f, 0.035f, 1.3f, 0, 1.25f, 1, "#f5f6df");
            Coord.Box(t, 2.25f, 0.17f, 0.35f, 0, 0.5f, 1.7f, "#c6cdd1");
            Coord.Box(t, 1.9f, 0.2f, 0.27f, 0, 0.55f, -1.5f, "#323d48");
            Coord.Box(t, 2.3f, 0.17f, 0.55f, 0, 1.5f, -1.25f, col);
            Coord.Box(t, 1.1f, 0.85f, 0.42f, 0, 1.12f, -0.4f, "#253240");
            Coord.Primitive(PrimitiveType.Sphere, new Vector3(0, 1.45f, -0.25f), new Vector3(0.86f, 1.06f, 0.77f), "#f8e6d2", t);
            Coord.Primitive(PrimitiveType.Sphere, new Vector3(0, 2.15f, -0.2f), new Vector3(1.3f, 1.25f, 1.27f), col, t);
            Coord.Primitive(PrimitiveType.Sphere, new Vector3(0, 2.16f, 0.11f), new Vector3(1.02f, 0.6f, 0.8f), "#142933", t);
            foreach (float side in new[] { -1f, 1f })
            {
                Coord.Primitive(PrimitiveType.Sphere, new Vector3(side * 0.48f, 1.52f, 0.28f), new Vector3(0.38f, 0.38f, 0.72f), "#f6e6c9", t);
                Coord.Box(t, 0.19f, 0.21f, 0.2f, side * 0.45f, 1.5f, 0.63f, "#263642");
            }
            // Wheels, as in the source: x ±1.05, z -0.95 / 1.06, r 0.46, w 0.4.
            foreach (float x in new[] { -1.05f, 1.05f })
                foreach (float z in new[] { -0.95f, 1.06f })
                {
                    var wheel = Coord.Primitive(PrimitiveType.Cylinder, new Vector3(x, 0.48f, z), new Vector3(0.92f, 0.4f, 0.92f), "#17212b", go.transform);
                    wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
                    view.Wheels.Add(wheel);
                }
            foreach (float x in new[] { -0.65f, 0.65f })
                Coord.Primitive(PrimitiveType.Cylinder, new Vector3(x, 0.8f, -1.5f), new Vector3(0.26f, 0.55f, 0.26f), "#6a7b85", t);
            }
            else
            {
                view._authoredKart = model.transform;
                view._kartRest = model.transform.localRotation;
                foreach (var pivot in model.GetComponentsInChildren<Transform>())
                    if (pivot.name.StartsWith("Wheel_Front_") || pivot.name.StartsWith("Wheel_Rear_"))
                        view.Wheels.Add(pivot.gameObject);
                TintPaint(model, col);
            }
            view.Body = t.gameObject;
            view._bodyOrigin = t.localPosition;
            view._bodyRest = t.localRotation;

            var shield = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shield.transform.SetParent(go.transform, false);
            shield.transform.localPosition = new Vector3(0, 1, 0);
            shield.transform.localScale = Vector3.one * 4.2f;
            var shieldCol = shield.GetComponent<Collider>(); if (shieldCol != null) Destroy(shieldCol);
            var sm = shield.GetComponent<Renderer>();
            view._shieldMat = Coord.TransparentMaterial("#d7fa52", 0.14f);
            sm.sharedMaterial = view._shieldMat;
            sm.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shield.SetActive(false); view.Shield = shield;

            var ice = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ice.transform.SetParent(go.transform, false);
            ice.transform.localPosition = new Vector3(0, 1.3f, 0);
            ice.transform.localScale = new Vector3(2.9f, 3.1f, 3.9f);
            var iceCol = ice.GetComponent<Collider>(); if (iceCol != null) Destroy(iceCol);
            var im = ice.GetComponent<Renderer>();
            view._iceMat = Coord.TransparentMaterial("#97e8ff", 0.39f);
            im.sharedMaterial = view._iceMat;
            im.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ice.SetActive(false); view.Ice = ice;

            var spikes = new GameObject("Spikes");
            spikes.transform.SetParent(go.transform, false);
            spikes.transform.localPosition = new Vector3(0, 0.9f, 0);
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2;
                var offset = new Vector3(Mathf.Sin(a) * 3.2f, -0.48f, Mathf.Cos(a) * 3.2f);
                var mace = GameArt.Spawn("spiky", spikes.transform, false);
                if (mace != null)
                {
                    mace.transform.localPosition = offset;
                    mace.transform.localScale *= 0.85f;
                }
                else Coord.Primitive(PrimitiveType.Sphere, offset + Vector3.up * 0.48f, Vector3.one * 0.9f, "#ae90ed", spikes.transform);
            }
            spikes.SetActive(false); view.Spikes = spikes;
            view._star = GameArt.Spawn("star", go.transform, false);
            if (view._star != null)
            {
                view._star.transform.localPosition = Vector3.up * 1.88f;
                view._star.transform.localScale *= 0.65f;
                view._star.SetActive(false);
            }

            var mount = new GameObject("WeaponMount");
            view._utilitySocket = model != null ? GameArt.Find(model.transform, "Utility_Mount") : null;
            // Copy the socket position in world units. An FBX pivot may carry its own unit conversion.
            mount.transform.SetParent(go.transform, false);
            mount.transform.localPosition = new Vector3(0, 0.20f, 0.55f);
            if (view._utilitySocket != null) mount.transform.position = view._utilitySocket.position;
            view.WeaponMount = mount;

            var label = new GameObject("NameLabel");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0, 2.49f, 0);
            var tm = label.AddComponent<TextMesh>();
            Coord.StyleTextMesh(tm);
            tm.text = p.Name; tm.color = Color.white; tm.fontSize = 36; tm.anchor = TextAnchor.MiddleCenter; tm.characterSize = 0.2f;
            view._label = tm; view.LabelObj = label;
            return view;
        }

        public void Sync(Player p, float dt, float clock, string myId, IArenaTerrain terrain = null)
        {
            // renderer.ts animate(): lerp position, smooth rotation, body bob/tilt,
            // wheel spin, shield/ice/spikes visibility, weapon barrel rebuild.
            gameObject.SetActive(p.Respawn <= 0);
            if (p.Respawn > 0) return;
            var target = Coord.ToUnity(p);
            if (Vector3.Distance(transform.position, target) > 12) transform.position = target;
            else transform.position = Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-dt * 20));
            float currentY = transform.rotation.eulerAngles.y * Mathf.Deg2Rad;
            float diff = (float)GameConstants.AngleDiff(p.Angle, currentY);
            transform.rotation = Quaternion.Euler(0, (currentY + diff * (1 - Mathf.Exp(-dt * 22))) * Mathf.Rad2Deg, 0);
            Body.transform.localRotation = _bodyRest * Quaternion.Euler(0, 0, (float)(-p.Input.Steer * p.Speed * 0.09));
            float bob = Mathf.Abs((float)p.Speed) > 0.5f ? Mathf.Sin(clock * 30) * 0.015f : 0;
            Body.transform.localPosition = _bodyOrigin + Body.transform.parent.InverseTransformVector(transform.up * bob);
            foreach (var w in Wheels)
            {
                float spin = _authoredKart != null ? (float)p.Speed * dt * Mathf.Rad2Deg / 0.44f : (float)p.Speed * dt * 1.7f;
                w.transform.Rotate(spin, 0, 0, Space.Self);
            }
            if (_authoredKart != null && terrain != null)
            {
                var ahead = Coord.Forward(p.Angle) * 0.82f;
                double front = terrain.GroundHeight(p.X + ahead.x, p.Z + ahead.z, p.Y + 0.58);
                double rear = terrain.GroundHeight(p.X - ahead.x, p.Z - ahead.z, p.Y + 0.58);
                float pitch = System.Math.Abs(front - rear) < 0.85
                    ? -Mathf.Atan2((float)(front - rear), 1.64f) * Mathf.Rad2Deg : 0;
                _terrainPitch = Mathf.Lerp(_terrainPitch, pitch, 1 - Mathf.Exp(-dt * 10f));
                _authoredKart.localRotation = Quaternion.Euler(_terrainPitch, 0, 0) * _kartRest;
            }
            if (_utilitySocket != null)
            {
                WeaponMount.transform.position = _utilitySocket.position;
                WeaponMount.transform.localRotation = Quaternion.Euler(_terrainPitch, 0, 0);
            }
            Shield.SetActive(p.Shield > 0 || (p.Weapon == WeaponKind.Star && p.Active > 0));
            Shield.transform.localScale = Vector3.one * 4.2f * (1 + Mathf.Sin(clock * 7) * 0.03f);
            bool blue = p.Shield > 0;
            if (_shieldMat != null && blue != _shieldBlue)
            {
                _shieldBlue = blue;
                var shieldColor = blue ? new Color(0.47f, 0.81f, 1f, 0.14f) : new Color(0.84f, 0.98f, 0.32f, 0.14f);
                if (_shieldMat.HasProperty("_BaseColor")) _shieldMat.SetColor("_BaseColor", shieldColor);
                if (_shieldMat.HasProperty("_Color")) _shieldMat.SetColor("_Color", shieldColor);
            }
            Ice.SetActive(p.Frozen > 0);
            Spikes.SetActive(p.Weapon == WeaponKind.Spiky && p.Active > 0);
            Spikes.transform.rotation = Quaternion.Euler(0, clock * 4 * Mathf.Rad2Deg, 0);
            if (_star != null) _star.SetActive(p.Weapon == WeaponKind.Star && p.Active > 0);
            LabelObj.SetActive(p.Id != myId);
            _label.text = p.Name;
            if (_lastWeapon != p.Weapon)
            {
                _lastWeapon = p.Weapon;
                if (_mountedArt != null) Destroy(_mountedArt);
                _rotor = null;
                if (p.Weapon.HasValue && p.Weapon != WeaponKind.Spiky && p.Weapon != WeaponKind.Star)
                {
                    _mountedArt = GameArt.Spawn(WeaponKindNames.ToKey(p.Weapon.Value), WeaponMount.transform, false);
                    if (_mountedArt != null)
                    {
                        _mountedArt.transform.localScale *= p.Weapon == WeaponKind.Fake ? 0.47f : 0.82f;
                        _rotor = GameArt.Find(_mountedArt.transform, "Barrel_Rotor");
                    }
                }
            }
            if (_rotor != null && p.Active > 0) _rotor.Rotate(WeaponMount.transform.forward, dt * 710, Space.World);
            // Billboard the name label toward the camera.
            if (Camera.main != null) LabelObj.transform.rotation = Quaternion.LookRotation(LabelObj.transform.position - Camera.main.transform.position);
        }

        private static void TintPaint(GameObject model, string hex)
        {
            var color = Coord.Hex(hex);
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            properties.SetColor("_BaseColor", color);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                    if (shared[i] != null && (shared[i].name.Contains("Poppy") || shared[i].name.Contains("Lagoon") ||
                        shared[i].name.Contains("Marigold")))
                        renderer.SetPropertyBlock(properties, i);
            }
        }

        private void OnDestroy()
        {
            if (_shieldMat != null) Destroy(_shieldMat);
            if (_iceMat != null) Destroy(_iceMat);
        }
    }
}

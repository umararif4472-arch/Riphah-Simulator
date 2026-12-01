// Camera, ported from renderer.ts animate() follow + demo branches.
// Follow: behind kart 11.7 units, +7.5 height, clamped, lerp 1-exp(-dt*6),
// lookAt kart + forward*6, height +1.3, FOV 57 + |speed|*0.15.
// Demo (no local player): slow orbit, lookAt (4,0,0), FOV 51.
using UnityEngine;
using SmashKarts.Core;

namespace SmashKarts.Runtime
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public float Shake;
        // Camera position clamp; GameManager narrows it for smaller layouts.
        public float ClampX = 49, ClampZ = 41;
        public bool AvoidCampusGeometry;
        private float _clock;
        private bool _following;

        public void ResetFollow() => _following = false;

        public void UpdateCamera(Player me, Transform kartTransform, float dt)
        {
            _clock += dt;
            var cam = Camera.main;
            if (cam == null) return;
            if (me == null || kartTransform == null)
            {
                float a = _clock * 0.035f;
                var v = new Vector3(54 * Mathf.Cos(a), 43, 58 * Mathf.Sin(a) + 50);
                cam.transform.position = Vector3.Lerp(cam.transform.position, v, 0.03f);
                cam.transform.LookAt(new Vector3(4, 0, 0));
                cam.fieldOfView = 51;
                return;
            }
            var focus = kartTransform.position;
            var forward = Coord.Forward(me.Angle);
            var pos = new Vector3(
                Mathf.Clamp(focus.x - forward.x * 11.7f, -ClampX, ClampX),
                focus.y + 7.5f,
                Mathf.Clamp(focus.z - forward.z * 11.7f, -ClampZ, ClampZ));
            if (AvoidCampusGeometry)
                pos = ClearPath(focus + Vector3.up * 1.42f, pos);
            cam.transform.position = _following ? Vector3.Lerp(cam.transform.position, pos, 1 - Mathf.Exp(-dt * 7)) : pos;
            if (AvoidCampusGeometry)
                cam.transform.position = ClearPath(focus + Vector3.up * 1.42f, cam.transform.position);
            _following = true;
            Shake = Mathf.Max(0, Shake - dt * 2);
            cam.transform.position += new Vector3((Random.value - 0.5f) * Shake, (Random.value - 0.5f) * Shake, 0);
            float lookAhead = AvoidCampusGeometry && Vector3.Distance(focus, cam.transform.position) < 4 ? 3f : 6f;
            cam.transform.LookAt(new Vector3(focus.x + forward.x * lookAhead, focus.y + 1.3f, focus.z + forward.z * lookAhead));
            cam.fieldOfView = 57 + Mathf.Abs((float)me.Speed) * 0.15f;
        }

        private static Vector3 ClearPath(Vector3 focus, Vector3 camera)
        {
            var offset = camera - focus;
            if (offset.sqrMagnitude > 0.001f && Physics.SphereCast(focus, 0.24f, offset.normalized, out var hit,
                offset.magnitude, CampusTerrain.GeometryMask, QueryTriggerInteraction.Ignore))
                return focus + offset.normalized * Mathf.Max(0.38f, hit.distance - 0.36f);
            return camera;
        }
    }
}

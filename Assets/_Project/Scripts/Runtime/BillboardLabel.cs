// Keeps a world-space TextMesh (arena signs, loot box "?") facing the camera.
// TextMesh text reads correctly from its -Z side, so the label's +Z axis
// points away from the camera.
using UnityEngine;

namespace SmashKarts.Runtime
{
    public sealed class BillboardLabel : MonoBehaviour
    {
        private Camera _cam;

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            var away = transform.position - _cam.transform.position;
            if (away.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(away);
        }
    }
}

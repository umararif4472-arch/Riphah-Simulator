using System;
using System.Collections.Generic;
using SmashKarts.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmashKarts.Runtime
{
    internal static class GameArt
    {
        private static readonly Dictionary<string, GameObject> Models = new();

        public static GameObject Spawn(string key, Transform parent, bool castShadows = true)
        {
            if (!Models.TryGetValue(key, out var asset))
            {
                asset = Resources.Load<GameObject>("Riphah/Models/" + key);
                if (asset != null) Models[key] = asset;
            }
            if (asset == null) return null;

            var model = UnityEngine.Object.Instantiate(asset, parent, false);
            model.name = key;
            var heading = Find(model.transform, "ArtForward");
            if (heading != null)
            {
                var delta = heading.position - model.transform.position;
                var local = parent == null ? delta : parent.InverseTransformDirection(delta);
                local.y = 0;
                if (local.sqrMagnitude > 0.01f)
                    model.transform.localRotation = Quaternion.FromToRotation(local, Vector3.forward) * model.transform.localRotation;
            }
            if (!castShadows)
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            return model;
        }

        public static Transform Find(Transform root, string prefix)
        {
            if (root.name.StartsWith(prefix, StringComparison.Ordinal)) return root;
            foreach (Transform child in root)
            {
                var match = Find(child, prefix);
                if (match != null) return match;
            }
            return null;
        }

        public static string KartKey(int color) => color switch
        {
            1 or 3 or 5 => "street_finch",
            2 or 6 => "tide_runner",
            _ => "dune_zip",
        };

        public static string ProjectileKey(WeaponKind kind) => kind switch
        {
            WeaponKind.Bullets => "bullet_projectile",
            WeaponKind.Rockets => "rocket_projectile",
            WeaponKind.Cannon => "cannonball_projectile",
            WeaponKind.Nuke => "nuke_projectile",
            WeaponKind.Snow => "snowball_projectile",
            _ => WeaponKindNames.ToKey(kind),
        };
    }
}

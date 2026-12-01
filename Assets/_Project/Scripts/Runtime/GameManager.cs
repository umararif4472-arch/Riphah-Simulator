// Vertical-slice match driver: local bot practice, as in connection.ts
// practice mode — GameRoom, player 'you', bots to 5 total, 30 Hz tick,
// snapshot each tick, views synced from the snapshot.
// Online play is OnlineClient.cs (Phase 9); this file does not fake it.
using UnityEngine;
using SmashKarts.Core;
using System.Collections.Generic;
using System.Linq;

namespace SmashKarts.Runtime
{
    public sealed class GameManager : MonoBehaviour
    {
        public string PlayerName = "Driver";
        public int PlayerColor = 0;

        private GameRoom _room;
        private OnlineClient _online;
        private Snapshot _onlineSnapshot;
        private string _onlineMyId = "you";
        private bool _isOnline;
        private ArenaBuilder _arena;
        private bool _arenaIsCampus;
        private Effects _effects;
        private SynthAudio _audio;
        private CameraFollow _camera;
        private GameUI _ui;
        private LobbyUI _lobby;
        private Dictionary<string, KartView> _karts = new();
        private readonly Dictionary<int, (WeaponKind kind, GameObject view)> _shots = new();
        private readonly Dictionary<WeaponKind, Stack<GameObject>> _shotPool = new();
        private readonly HashSet<int> _liveShots = new();
        private readonly List<int> _expiredShots = new();
        private readonly HashSet<string> _liveKarts = new();
        private readonly List<string> _expiredKarts = new();
        private Snapshot _practiceSnapshot;
        private int _newestEventId = -1;
        private string _arenaName = "Sunset Circuit";
        private float _acc, _clock;

        private void Start()
        {
            // Main camera + lights are set up by ArenaBuilder; ensure a camera exists.
            if (Camera.main == null)
            {
                // Tag it MainCamera, otherwise Camera.main stays null and the
                // next line throws (e.g. in an empty PlayMode test scene).
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            Camera.main.fieldOfView = 57; Camera.main.nearClipPlane = 0.1f; Camera.main.farClipPlane = 350f;
            Camera.main.transform.position = new Vector3(54, 42, 62);
            Camera.main.transform.LookAt(Vector3.zero);

            _arena = gameObject.AddComponent<ArenaBuilder>(); _arena.Build();
            _effects = gameObject.AddComponent<Effects>();
            _audio = gameObject.AddComponent<SynthAudio>(); _audio.StartAudio();
            _audio.SetMuted(PlayerPrefs.GetInt("muted", 0) == 1);
            _camera = gameObject.AddComponent<CameraFollow>();
            _ui = gameObject.AddComponent<GameUI>(); _ui.Build();

            // Lobby first (Phase 7). The match starts only when the player
            // chooses practice or an online join. Until then the camera runs
            // in demo orbit mode, as in the source lobby.
            var lobby = gameObject.AddComponent<LobbyUI>();
            _lobby = lobby;
            _online = gameObject.AddComponent<OnlineClient>();
            _online.OnSnapshot += snap => _onlineSnapshot = snap;
            _online.OnJoined += (id, code) => { _onlineMyId = id; _lobby?.Hide(); };
            _online.OnError += msg =>
            {
                _lobby?.ShowStatus(msg);
                // A failed connection must not leave the match loop stuck in
                // online mode: Practice Alone would never render afterwards.
                if (_onlineSnapshot == null) _isOnline = false;
            };
            lobby.Build(this, _online);
        }

        public void StartOnline(string action, string name, int color, string code, bool bots, string endpoint)
        {
            PlayerName = name; PlayerColor = color;
            ResetMatchViews();
            _room = null;
            if (_arenaIsCampus) _arena.Build();
            _arenaIsCampus = false;
            _arenaName = GameRoom.ClassicLayout.Name;
            SetCameraArena(GameRoom.ClassicLayout);
            _isOnline = true; _onlineMyId = "you";
            _online.Configure(endpoint, action, name, color, code, bots);
            _online.Connect();
        }

        // Test API (no gameplay change): PlayMode tests read the match
        // state through these instead of private fields.
        public bool HasPracticeRoom => _room != null;
        public Snapshot GetCurrentSnapshot() => _room != null ? _room.Snapshot() : _onlineSnapshot;

        public void SetMuted(bool muted) { if (_audio != null) _audio.SetMuted(muted); }

        public void StartPractice(string name, int color, bool campus = false)
        {
            // Leave any online attempt first (see OnError above).
            if (_online != null) _online.Close();
            _isOnline = false; _onlineSnapshot = null; _onlineMyId = "you";
            PlayerName = name; PlayerColor = color;
            ResetMatchViews();
            ArenaLayout layout = campus ? _arena.BuildCampus() : GameRoom.ClassicLayout;
            if (!campus && _arenaIsCampus) _arena.Build();
            _room = new GameRoom("PRACTICE", null, layout);
            _arenaIsCampus = campus;
            _arenaName = layout.Name;
            SetCameraArena(layout);
            _room.AddPlayer("you", PlayerName, PlayerColor, false);
            _room.AddBots(layout.Terrain != null ? 8 : 5);
            _practiceSnapshot = _room.Snapshot();
        }

        private void SetCameraArena(ArenaLayout layout)
        {
            float margin = layout.Terrain != null ? 0 : layout == ArenaLayout.Campus ? -1 : 3;
            _camera.ClampX = (float)layout.HalfX + margin;
            _camera.ClampZ = (float)layout.HalfZ + margin;
            _camera.AvoidCampusGeometry = layout.Terrain != null;
            _camera.ResetFollow();
        }

        private void ResetMatchViews()
        {
            foreach (var value in _karts.Values) Destroy(value.gameObject);
            _karts.Clear();
            foreach (var shot in _shots.Values) ReturnProjectile(shot.kind, shot.view);
            _shots.Clear();
            _onlineSnapshot = null;
            _newestEventId = -1;
            _acc = 0;
            _ui.ResetMatch();
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            if (_isOnline)
            {
                _online.SetInput(InputProvider.Get());
                if (_onlineSnapshot != null) SyncOnline(_onlineSnapshot);
                else _camera.UpdateCamera(null, null, Time.deltaTime);
                return;
            }
            if (_room == null)
            {
                _camera.UpdateCamera(null, null, Time.deltaTime);
                return;
            }
            _acc += Mathf.Min(Time.deltaTime, 0.2f);
            if (_acc >= 1f / 30f)
            {
                _room.SetInput("you", InputProvider.Get());
                while (_acc >= 1f / 30f)
                {
                    _room.Step();
                    _acc -= 1f / 30f;
                }
                _practiceSnapshot = _room.Snapshot();
            }
            Sync(_practiceSnapshot);
        }

        private void SyncOnline(Snapshot snap) => Sync(snap);

        private void Sync(Snapshot snap)
        {
            // Remove departed karts / shots.
            _liveKarts.Clear();
            _expiredKarts.Clear();
            foreach (var player in snap.Players) _liveKarts.Add(player.Id);
            foreach (var id in _karts.Keys)
                if (!_liveKarts.Contains(id)) _expiredKarts.Add(id);
            foreach (var id in _expiredKarts)
            {
                Destroy(_karts[id].gameObject);
                _karts.Remove(id);
            }
            _liveShots.Clear();
            _expiredShots.Clear();
            foreach (var projectile in snap.Projectiles) _liveShots.Add(projectile.Id);
            foreach (var id in _shots.Keys)
                if (!_liveShots.Contains(id)) _expiredShots.Add(id);
            foreach (var id in _expiredShots)
            {
                var shot = _shots[id];
                ReturnProjectile(shot.kind, shot.view);
                _shots.Remove(id);
            }

            Player me = snap.Players.FirstOrDefault(p => p.Id == _onlineMyId);
            foreach (var p in snap.Players)
            {
                if (!_karts.TryGetValue(p.Id, out var view)) { view = KartView.Create(p); _karts[p.Id] = view; }
                view.Sync(p, Time.deltaTime, _clock, _onlineMyId, _room?.Layout.Terrain);
                if (p.Id == _onlineMyId) _audio.SetSpeed(p.Speed);
            }

            // Loot boxes: visible + rotating + bobbing, as in renderer.ts.
            for (int i = 0; i < _arena.LootBoxes.Count && i < snap.Boxes.Count; i++)
            {
                var box = snap.Boxes[i];
                var go = _arena.LootBoxes[i];
                go.SetActive(box.Ready <= snap.T);
                go.transform.rotation = Quaternion.Euler(0, _clock * 0.9f + i, 0);
                go.transform.position = Coord.ToUnity(box.X, box.Y + 0.53 + Mathf.Sin(_clock * 2 + i) * 0.11, box.Z);
            }

            // Projectiles.
            foreach (var q in snap.Projectiles)
            {
                if (!_shots.TryGetValue(q.Id, out var shot))
                {
                    shot = (q.Kind, RentProjectile(q.Kind));
                    _shots[q.Id] = shot;
                }
                var go = shot.view;
                go.transform.position = Coord.ToUnity(q);
                var vel = new Vector3((float)q.Vx, (float)q.Vy, (float)q.Vz);
                if (vel.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(vel);
                else if (q.Kind == WeaponKind.Fake)
                {
                    go.transform.rotation = Quaternion.Euler(0, _clock * 0.9f, 0);
                    go.transform.position += Vector3.up * Mathf.Sin(_clock * 2) * 0.11f;
                }
            }

            // New events -> effects + audio + camera shake.
            foreach (var e in snap.Events)
            {
                if (e.Id <= _newestEventId) continue;
                _newestEventId = e.Id;
                _effects.OnEvent(e);
                if (e.Kind == "smash") _ui.RecordElimination(e);
                if (e.Kind == "shot") _audio.Shot(e.Weapon == WeaponKind.Cannon || e.Weapon == WeaponKind.Nuke);
                else if (e.Kind == "explosion" || e.Kind == "smash") _audio.Explosion((float)e.Size / 5f);
                else if (e.Kind == "pickup") _audio.Pickup();
                if (e.Kind == "explosion" && me != null) _camera.Shake = Mathf.Max(_camera.Shake, (float)e.Size * 0.05f);
            }
            _camera.UpdateCamera(me, me != null && _karts.TryGetValue(me.Id, out var mv) ? mv.transform : null, Time.deltaTime);
            _ui.UpdateUI(snap, me, _arenaName);
        }

        private GameObject RentProjectile(WeaponKind kind)
        {
            if (_shotPool.TryGetValue(kind, out var pool) && pool.Count > 0)
            {
                var cached = pool.Pop();
                cached.transform.rotation = Quaternion.identity;
                cached.SetActive(true);
                return cached;
            }
            var go = new GameObject("Projectile " + kind);
            go.transform.SetParent(transform, false);
            var model = GameArt.Spawn(GameArt.ProjectileKey(kind), go.transform, false);
            if (model == null)
                Coord.Primitive(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.7f, Weapons.Defs[kind].Color, go.transform);
            else if (kind == WeaponKind.Fake || kind == WeaponKind.Mines)
                model.transform.localPosition = Vector3.up * (kind == WeaponKind.Fake ? 0.28f : -0.25f);
            else
            {
                if (kind == WeaponKind.Bullets) model.transform.localScale *= 1.3f;
                if (kind == WeaponKind.Nuke) model.transform.localScale *= 1.4f;
                var pivot = GameArt.Find(model.transform, "Flight_Pivot");
                model.transform.localPosition = pivot != null
                    ? -go.transform.InverseTransformPoint(pivot.position) : Vector3.down * 0.5f;
            }
            return go;
        }

        private void ReturnProjectile(WeaponKind kind, GameObject view)
        {
            if (!_shotPool.TryGetValue(kind, out var pool)) _shotPool[kind] = pool = new Stack<GameObject>();
            if (pool.Count >= (kind == WeaponKind.Bullets ? 64 : 18)) Destroy(view);
            else
            {
                view.SetActive(false);
                pool.Push(view);
            }
        }
    }
}

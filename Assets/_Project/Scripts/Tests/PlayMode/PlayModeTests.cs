// PlayMode tests: Runtime integration while the game runs.
// These run in the Unity Test Runner (PlayMode), not on the authoring
// machine: no Unity Editor is available here, so they are file-checked
// only until CI runs them. They need no hand-authored scene: the test
// runner provides an empty scene, and GameManager/ArenaBuilder/KartView
// build their objects procedurally, as in the game itself.
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using System.Linq;
using UnityEngine.UI;
using SmashKarts.Core;
using SmashKarts.Runtime;

namespace SmashKarts.Tests
{
    public sealed class PlayModeTests
    {
        private GameObject _root;

        [TearDown]
        public void Cleanup()
        {
            if (_root != null) Object.Destroy(_root);
            _root = null;
        }

        [UnityTest]
        public IEnumerator ArenaBuildsSeventeenLootBoxes()
        {
            _root = new GameObject("ArenaTest");
            var arena = _root.AddComponent<ArenaBuilder>();
            arena.Build();
            Assert.AreEqual(17, arena.LootBoxes.Count);
            Assert.Greater(_root.GetComponentsInChildren<Transform>().Length, 50);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KartViewCreatesFourWheels()
        {
            var p = new Player { Id = "t1", Name = "Tester", Color = 0, X = 0, Y = 0, Z = 0, Angle = 0 };
            var view = KartView.Create(p);
            _root = view.gameObject;
            Assert.AreEqual(4, view.Wheels.Count);
            Assert.IsNotNull(view.Body);
            Assert.AreEqual("t1", view.PlayerId);
            Assert.IsTrue(view.Wheels.All(w => w.name.StartsWith("Wheel_")));
            p.Weapon = WeaponKind.Rockets;
            view.Sync(p, 1f / 60, 0, p.Id);
            var launcher = view.WeaponMount.GetComponentsInChildren<Renderer>();
            Assert.That(launcher.Length, Is.GreaterThan(0));
            Assert.True(launcher.All(renderer => renderer.bounds.size.magnitude < 4),
                "Imported weapons should retain their scale when attached to a kart.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PracticeStartsFivePlayersAndBotsMove()
        {
            _root = new GameObject("GameManagerTest");
            var manager = _root.AddComponent<GameManager>();
            yield return null; // GameManager.Start builds arena, UI, lobby.
            Assert.IsNotNull(manager.GetComponent<LobbyUI>());

            manager.StartPractice("Tester", 0);
            var before = manager.GetCurrentSnapshot();
            Assert.IsNotNull(before);
            Assert.AreEqual(5, before.Players.Count); // player + 4 bots.
            var botBefore = before.Players.First(p => p.Bot);
            var bx = botBefore.X; var bz = botBefore.Z;

            yield return new WaitForSeconds(4.1f); // Three-second countdown followed by one second of driving.
            var after = manager.GetCurrentSnapshot();
            Assert.IsNotNull(after);
            var botAfter = after.Players.First(p => p.Id == botBefore.Id);
            var moved = System.Math.Sqrt((botAfter.X - bx) * (botAfter.X - bx) + (botAfter.Z - bz) * (botAfter.Z - bz));
            Assert.Greater(moved, 0.1, "A bot should have driven away from its spawn in 1 second.");
        }

        [UnityTest]
        public IEnumerator CampusUsesImportedGeometryAndBothRoadLevels()
        {
            _root = new GameObject("Expanded Campus Test");
            var arena = _root.AddComponent<ArenaBuilder>();
            var layout = arena.BuildCampus();
            Assert.That(layout.Terrain, Is.Not.Null);
            Assert.AreEqual(12, layout.Spawns.Length);
            Assert.AreEqual(28, arena.LootBoxes.Count);
            Assert.Greater(_root.GetComponentsInChildren<MeshCollider>().Length, 40);
            Assert.True(arena.LootBoxes.All(box => box.transform.Find("mystery_box") != null));

            foreach (int index in new[] { 24, 25 })
            {
                var upper = layout.BoxPositions[index];
                Assert.That(upper[2], Is.InRange(3.3, 3.5));
                foreach (double offset in new[] { -3.1, 3.1 })
                {
                    double z = upper[1] + offset;
                    double floor = layout.Terrain.GroundHeight(upper[0], z, 1.3);
                    Assert.That(floor, Is.InRange(0.0, 0.20));
                    Assert.False(layout.Terrain.Blocked(upper[0], floor, z, 1.1));
                    Assert.True(layout.Terrain.SegmentBlocked(upper[0], floor + 1, z, upper[0], 4, z));
                }
            }
            Assert.True(layout.Spawns.All(s => !layout.Terrain.Blocked(s[0], s[3], s[1], 1.1)));
            Assert.That(layout.BoxPositions.Max(spot => spot[2]), Is.GreaterThan(3.7));

            var markers = _root.GetComponentsInChildren<Transform>();
            var start = markers.First(t => t.name == "Route_60").position;
            var end = markers.First(t => t.name == "Route_66").position;
            var room = new GameRoom("PRACTICE", () => 0, layout) { Elapsed = 0 };
            var kart = room.AddPlayer("you", "Tester");
            kart.X = start.x;
            kart.Z = start.z;
            kart.Y = start.y;
            kart.Angle = System.Math.Atan2(end.x - start.x, end.z - start.z);
            for (int frame = 0; frame < 177 && GameConstants.Hypot(kart.X - end.x, kart.Z - end.z) > 1.5; frame++)
            {
                room.SetInput(kart.Id, new SmashKarts.Core.Input { Throttle = .52 });
                room.Step();
            }
            Assert.That(GameConstants.Hypot(kart.X - end.x, kart.Z - end.z), Is.LessThan(1.5),
                "A kart should drive across the stair opening, median crossover, and north ramp.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScoreboardCountsEachEliminationOnceAndSortsTheWinnerFirst()
        {
            _root = new GameObject("Scoreboard Test");
            var ui = _root.AddComponent<GameUI>();
            ui.Build();

            var room = new GameRoom();
            var winner = room.AddPlayer("you", "Driver");
            var rival = room.AddPlayer("rival", "Rival");
            rival.Shield = 0;
            room.Damage(rival, 150, winner.Id, WeaponKind.Rockets);
            room.Damage(rival, 150, winner.Id, WeaponKind.Rockets);
            Assert.AreEqual(1, winner.Kills);
            Assert.AreEqual(1, rival.Deaths);
            Assert.AreEqual(1, room.Events.Count(e => e.Kind == "smash"));
            room.Elapsed = GameConstants.RoundSeconds;
            var snapshot = room.Snapshot();
            ui.UpdateUI(snapshot, snapshot.Players.First(p => p.Id == winner.Id), "Riphah Campus");
            var board = _root.transform.Find("Match HUD/Scoreboard");
            Assert.True(board.gameObject.activeInHierarchy);
            Assert.That(board.Find("Driver row 1/Driver").GetComponent<Text>().text, Does.Contain("Driver (You)"));
            Assert.That(board.Find("Driver row 1/Kills").GetComponent<Text>().text, Is.EqualTo("1"));
            Assert.That(board.Find("Driver row 2/Deaths").GetComponent<Text>().text, Is.EqualTo("1"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExpandedCampusStartsFromVisibleLobbyAndBotsPlay()
        {
            _root = new GameObject("Campus Match Test");
            var manager = _root.AddComponent<GameManager>();
            yield return null;
            var lobby = _root.transform.Find("Lobby UI");
            Assert.True(lobby.GetComponent<Canvas>().enabled);
            var campusButton = lobby.GetComponentsInChildren<Button>()
                .Single(button => button.GetComponentInChildren<Text>().text == "Play Riphah Campus");
            campusButton.onClick.Invoke();
            Assert.False(campusButton.gameObject.activeInHierarchy);
            var before = manager.GetCurrentSnapshot();
            Assert.AreEqual(8, before.Players.Count);
            Assert.AreEqual(28, before.Boxes.Count);
            foreach (var weapon in Weapons.Defs.Keys)
                Assert.NotNull(Resources.Load<GameObject>("Riphah/Models/" + WeaponKindNames.ToKey(weapon)));
            yield return new WaitForSeconds(4.8f);
            var after = manager.GetCurrentSnapshot();
            Assert.That(after.Phase, Is.EqualTo("playing"));
            Assert.That(after.Players.Count(p => p.Bot && before.Players.Any(old => old.Id == p.Id &&
                GameConstants.Hypot(old.X - p.X, old.Z - p.Z) > 2)), Is.GreaterThanOrEqualTo(5));
            Assert.That(_root.transform.Find("Match HUD").GetComponent<Canvas>().enabled, Is.True);
        }
    }
}

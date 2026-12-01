// Checks for the Riphah campus layout (ArenaLayout.Campus). Run after changing
// any number in ArenaLayout.cs: spawns / loot boxes must be on open ground, the
// open ground must be connected, and karts must not be able to leave it.
// Like the other tests these run in Unity (EditMode); not run on the authoring machine.
using NUnit.Framework;
using SmashKarts.Core;
using System;
using System.Collections.Generic;

namespace SmashKarts.Tests
{
    public sealed class CampusLayoutTests
    {
        private const double KartRadius = 1.1; // same radius GameRoom uses for kart movement

        // The campus switches ramps off through a static flag; leave it as other tests expect.
        [TearDown]
        public void RestoreRamps() { GameConstants.RampsEnabled = true; }

        private static GameRoom NewCampusRoom() => new GameRoom("CAMPUS", () => 0.4, ArenaLayout.Campus);

        [Test]
        public void SpawnsAndLootBoxesAreOnOpenGround()
        {
            var room = NewCampusRoom();
            Assert.GreaterOrEqual(ArenaLayout.Campus.Spawns.Length, GameConstants.MaxPlayers);
            foreach (var s in ArenaLayout.Campus.Spawns)
                Assert.IsFalse(room.Blocked(s[0], 0, s[1], KartRadius), $"spawn ({s[0]},{s[1]}) is blocked");
            foreach (var b in ArenaLayout.Campus.BoxPositions)
                Assert.IsFalse(room.Blocked(b[0], 0, b[1], KartRadius), $"loot box ({b[0]},{b[1]}) is blocked");
        }

        [Test]
        public void CampusIsFlat()
        {
            NewCampusRoom();
            Assert.AreEqual(0, GameConstants.GroundHeight(0, 0));
            Assert.AreEqual(0, GameConstants.GroundHeight(3, 10));
            new GameRoom("CLASSIC"); // classic arena turns the ramps back on
            Assert.AreEqual(3, GameConstants.GroundHeight(0, 0));
        }

        [Test]
        public void OpenGroundIsConnected()
        {
            // Flood fill the kart-centre grid (0.5 unit cells) from the first spawn;
            // every spawn and loot box must be reachable.
            var room = NewCampusRoom();
            const double step = 0.5;
            var start = ArenaLayout.Campus.Spawns[0];
            var seen = new HashSet<(int, int)>();
            var queue = new Queue<(int, int)>();
            (int, int) Cell(double x, double z) => ((int)Math.Round(x / step), (int)Math.Round(z / step));
            var c0 = Cell(start[0], start[1]);
            seen.Add(c0); queue.Enqueue(c0);
            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (cx + dx, cz + dz);
                    if (seen.Contains(n)) continue;
                    if (room.Blocked(n.Item1 * step, 0, n.Item2 * step, KartRadius)) continue;
                    seen.Add(n); queue.Enqueue(n);
                }
            }
            foreach (var s in ArenaLayout.Campus.Spawns)
                Assert.IsTrue(seen.Contains(Cell(s[0], s[1])), $"spawn ({s[0]},{s[1]}) is cut off");
            foreach (var b in ArenaLayout.Campus.BoxPositions)
                Assert.IsTrue(seen.Contains(Cell(b[0], b[1])), $"loot box ({b[0]},{b[1]}) is cut off");
        }

        [Test]
        public void KartCannotLeaveTheCourtyard()
        {
            var room = NewCampusRoom();
            room.Elapsed = 0;
            var p = room.AddPlayer("p", "Pilot");
            double hx = ArenaLayout.Campus.HalfX, hz = ArenaLayout.Campus.HalfZ;
            // Drive flat out in several directions from several spawn points.
            foreach (var angle in new[] { 0.0, Math.PI / 2, Math.PI, -Math.PI / 2, 0.8 })
            {
                room.Spawn(p);
                p.Angle = angle;
                for (int i = 0; i < 30 * 12; i++)
                {
                    room.SetInput("p", new Input { Throttle = 1, Steer = 0, Fire = false });
                    room.Step();
                    Assert.LessOrEqual(Math.Abs(p.X), hx, $"left the courtyard in x (angle {angle})");
                    Assert.LessOrEqual(Math.Abs(p.Z), hz, $"left the courtyard in z (angle {angle})");
                }
            }
        }
    }
}

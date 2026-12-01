// Arena description used by GameRoom: size, solid obstacles, loot-box spots and
// spawn points. Pure C# (no UnityEngine), so it can be unit tested.
//
// Two layouts exist:
//   * Classic - the original 92 x 76 "Sunset Circuit" arena with central ramps.
//     Online play always uses this one: the Node server has the same layout
//     hard-coded, so client and server must agree.
//   * Campus  - the open courtyard inside the Riphah International University
//     (Sahiwal) gate, in front of the main building. Offline practice only.
//
// Coordinates are game units: X across the courtyard, Z from the gate (-Z,
// south) towards the main building (+Z, north). Origin is the courtyard
// centre. One unit is roughly one metre of kart-scale; see docs/CAMPUS.md for
// how to calibrate the numbers below against the Blender model.
using System;

namespace SmashKarts.Core
{
    public interface IArenaTerrain
    {
        double GroundHeight(double x, double z, double ceiling);
        bool Blocked(double x, double y, double z, double radius);
        bool SegmentBlocked(double ax, double ay, double az, double bx, double by, double bz);
        (double x, double z) Waypoint(double x, double y, double z, double targetX, double targetY, double targetZ);
    }

    public sealed class ArenaLayout
    {
        public string Name;
        public double HalfX;          // karts/projectiles stay inside |x| < HalfX
        public double HalfZ;          // ... and |z| < HalfZ
        public bool Ramps;            // classic arena has the raised central crossing
        public IArenaTerrain Terrain; // mesh-based terrain for the imported campus
        public Obstacle[] Obstacles;
        public double[][] BoxPositions;
        public double[][] Spawns;     // x, z, angle (radians; forward = (sin a, cos a))

        // ------------------------------------------------------------------
        // Campus layout. Tune the constants here, then re-run the EditMode
        // tests (CampusLayoutTests) - they check spawns and loot boxes are not
        // inside obstacles and that the open ground is connected.
        // ------------------------------------------------------------------
        public const double CampusHalfX = 30;   // courtyard width  = 60
        public const double CampusHalfZ = 22;   // courtyard length = 44 (gate -> building)

        private static ArenaLayout _campus;
        public static ArenaLayout Campus => _campus ??= new ArenaLayout
        {
            Name = "Riphah Campus",
            HalfX = CampusHalfX,
            HalfZ = CampusHalfZ,
            Ramps = false,
            Obstacles = new[]
            {
                // Two raised lawns with brick kerbs. Karts cannot cross them
                // (height 0.8 blocks anything at ground level); shots fly over.
                new Obstacle(-18, 1, 12, 26, 0.8) { Tag = "lawn" },
                new Obstacle(14, 1, 20, 26, 0.8) { Tag = "lawn" },
                // The two wooden benches / planters on the central road.
                new Obstacle(-8, -3, 1.4, 8, 0.9) { Tag = "bench" },
                new Obstacle(-2, 6, 1.4, 8, 0.9) { Tag = "bench" },
            },
            BoxPositions = new[]
            {
                // gate-side strip (kept clear of the spawn row, which is further from the lawns)
                new double[] { -24, -14.3 }, new double[] { -8, -14.3 }, new double[] { 8, -14.3 }, new double[] { 24, -14.3 },
                // building-side strip
                new double[] { -24, 16 }, new double[] { -8, 16 }, new double[] { 8, 16 }, new double[] { 24, 16 },
                // side lanes and the central road
                new double[] { -27, 1 }, new double[] { 27, 1 }, new double[] { -4, -2 },
            },
            Spawns = new[]
            {
                // gate-side strip, facing east (+x)
                new double[] { -24, -18.5, Math.PI / 2 }, new double[] { -10, -18.5, Math.PI / 2 },
                new double[] { 6, -18.5, Math.PI / 2 },   new double[] { 22, -18.5, Math.PI / 2 },
                // building-side strip, facing west (-x)
                new double[] { 24, 19.5, -Math.PI / 2 },  new double[] { 10, 19.5, -Math.PI / 2 },
                new double[] { -6, 19.5, -Math.PI / 2 },  new double[] { -22, 19.5, -Math.PI / 2 },
            },
        };
    }
}

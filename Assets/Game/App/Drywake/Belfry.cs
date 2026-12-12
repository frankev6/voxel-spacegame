using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§3.1–3.3. All home positions are tyre or foot sole poses, facing local +Z.</summary>
    internal static partial class Belfry
    {
        internal static readonly Vector3 Spawn = new Vector3(0,5,-12);
        static Pose At(float x, float y, float z, float yaw) =>
            new Pose(new Vector3(x,y,z), Quaternion.Euler(0,yaw,0));

        static readonly Pose[] Bays =
        {
            At(  0,0,  0,   0), // Keel, central apron
            At(-14,0,  0, -12), // Spar, hoist
            At(-38,0,-16, -90), // Mantle, quarry
            At(-18,0,-26, 180), // Ballast, freight
            At( 17,0,  8,   0), // Kite, rail
            At( 36,0,-11,  90), // Splinter, side gate
            At(  6,0, -2,  12), // Needle, catwalk
            At( 20,1,-24, 180), // Vandal, raised bay
            At(-35,0, 22, -28), // Undertow, slipway
            At( 54,0, 10,   0)  // Breakwater, through-bay
        };

        internal static Pose Pitch(int index) => Bays[index];
        internal static Color32 Paint(byte tint) => new Color32(132,129,112,7);

        internal static void Foundations(VoxelBank works)
        {
            works.Box(-26,-.5f,-34,26,0,20);
            works.Box(-9,4.5f,-19,9,5,-11);
            for (int x = -8; x <= 8; x += 16)
            for (int z = -18; z <= -12; z += 6)
                works.Box(x-.5f,0,z-.5f,x+.5f,4.5f,z+.5f);
            works.Box(15,0,-30,25,1,-18);
            for (int i = 0; i < 4; ++i)
                works.Box(15,0,-32-2*i,25,.75f-.25f*i,-30-2*i);
            // One wheel crosses a proud sleeper. Offset rows put the other side in rebound.
            for (int i = 0; i < 5; ++i)
            {
                float x = (i&1) == 0 ? -2.5f : 0;
                works.Box(x,0,24+i*3,x+2.5f,.25f,24.75f+i*3);
            }
        }
    }
}

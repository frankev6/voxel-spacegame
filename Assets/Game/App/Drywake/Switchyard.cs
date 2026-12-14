using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§3.1–3.3. All home positions are tyre or foot sole poses, facing local +Z.</summary>
    internal static partial class Switchyard
    {
        internal static readonly Vector3 Spawn = new Vector3(0,5,-12);
        static Pose At(float x, float y, float z, float yaw) =>
            new Pose(new Vector3(x,y,z), Quaternion.Euler(0,yaw,0));

        [Game.Core.StaticStateOk("Fixed lookup, populated only at type initialization")]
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
            At( 54,0, 10,   0), // Breakwater, through-bay
            new Pose(Sounding.Ramp,Quaternion.identity)
        };

        internal static Pose Pitch(int index) => Bays[index];
        internal const byte Steel = 1, Iron = 2, Oxide = 3, Bone = 4, Ochre = 5, Teal = 6,
            Lamp = 7, Safety = 8, Marker = 9, Rubber = 10, Cold = 11, Leaf = 12, Lime = 13, Copper = 14;

        internal static Color32 Paint(byte tint) => tint switch
        {
            Steel => new Color32(119,118,109,7),
            Iron => new Color32(68,72,70,7),
            Oxide => new Color32(176,61,38,7),
            Bone => new Color32(214,206,176,7),
            Ochre => new Color32(219,149,57,7),
            Teal => new Color32(51,115,117,7),
            Lamp => new Color32(255,192,110,1),
            Safety => new Color32(240,174,61,8),
            Marker => new Color32(250,72,35,1),
            Rubber => new Color32(44,43,41,7),
            Cold => new Color32(132,219,230,1),
            Leaf => new Color32(67,121,39,7),
            Lime => new Color32(157,179,53,7),
            Copper => new Color32(224,108,36,7),
            _ => new Color32(147,144,130,7)
        };

        internal static void Foundations(VoxelBank w)
        {
            // The inspection trench is open right through the deck. A side stair runs
            // down at its north end. Two narrow concrete lips can carry a pair of wheels.
            w.Box(-26,-.5f,-34,26,0,5);
            w.Box(-26,-.5f,5,-15,0,20);
            w.Box(-13,-.5f,5,26,0,20);
            w.Box(-15,-.5f,17,-13,0,20);
            w.Box(-15.25f,-2.5f,5,-15,0,17,Ochre);
            w.Box(-13,-2.5f,5,-12.75f,0,17,Ochre);
            w.Box(-15,-2.5f,5,-13,-2,17,Iron);
            w.Box(-15,-2.5f,4.75f,-13,0,5,Safety);
            w.Box(-15,-2.5f,17,-13,0,17.25f,Safety);
            for (int i = 0; i < 8; ++i)
                w.Box(-15,-2,13+i*.5f,-13,-1.75f+i*.25f,13.5f+i*.5f,Steel);
            for (int z = 5; z < 13; z += 2)
                w.Box(-15.25f,-1,z,-15,-.75f,z+1,Lamp);
            for (int i = -28; i < 20; i += 4)
            for (int sign = -1; sign <= 1; sign += 2)
                w.Box(sign*3,-.25f,i,sign*3+.25f,0,i+2.5f,Bone);
            for (int x = -24; x < 26; x += 6)
            {
                w.Box(x,-.25f,-10,x+4,0,-9.75f,Ochre);
                w.Box(x,-.25f,18.5f,x+4,0,19,Iron);
            }
            w.Box(-9,4.5f,-19,9,5,-11,Steel);
            w.Box(-9,4.5f,-11.5f,9,5,-11,Safety);
            for (int x = -8; x <= 8; x += 16)
            for (int z = -18; z <= -12; z += 6) Post(w,x,z,5);
            for (int i = 0; i < 19; ++i)
            {
                float z = -11+i*.5f, y = 4.75f-i*.25f;
                w.Box(-6.5f,y-.5f,z,-4,y,z+.5f,Steel);
                w.Box(-6.75f,y-.5f,z,-6.5f,y+.25f,z+.5f,Ochre);
                w.Box(-4,y-.5f,z,-3.75f,y,z+.5f,Ochre);
            }
            // Narrow return for the bike to the right of the mezzanine. Clear the saddle.
            w.Box(9,4.5f,-16,13,5,-12,Teal);
            for (int i = 0; i < 19; ++i)
            {
                float z = -12+i, y = 4.75f-i*.25f;
                w.Box(10,y-.5f,z,13,y,z+1,Steel);
                w.Box(10,y-.25f,z,10.25f,y,z+1,Ochre);
                if (i%8 == 0) w.Box(12.5f,0,z,13,y,z+.5f,Iron);
            }
            w.Box(15,0,-30,25,1,-18,Teal);
            for (int i = 0; i < 3; ++i)
                w.Box(15,-.25f,-32-2*i,25,.75f-.25f*i,-30-2*i,Steel);
            for (int x = 16; x < 25; x += 7) w.Box(x,.75f,-30,x+.5f,1,-18,Bone);
            Gallery(w);
            Freight(w);
            Apron(w);
        }

        static void Post(VoxelBank w,float x,float z,float top)
        {
            w.Box(x-.5f,-.25f,z-.5f,x+.5f,top,z+.5f,Iron);
            w.Box(x-.75f,0,z-.75f,x+.75f,.75f,z+.75f,Steel);
            w.Box(x-.5f,.75f,z-.5f,x+.5f,1.25f,z+.5f,Safety);
            w.Box(x-.75f,top-.75f,z-.75f,x+.75f,top,z+.75f,Oxide);
        }

        static void Gallery(VoxelBank w)
        {
            // Two high galleries with roof access via the open stairwell behind the Diver.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side*8;
                w.Box(side<0 ? -9 : 3,5,-11.5f,side<0 ? -7 : 9,5.25f,-11,Ochre);
                w.Box(x,5,-11.5f,x+.25f,6,-11.25f,Ochre);
                if (side == 1)
                {
                    w.Box(3,5,-11.5f,3.25f,6,-11.25f,Ochre);
                    w.Box(3,5.75f,-11.5f,8.25f,6,-11.25f,Ochre);
                }
                float wall = side < 0 ? -26 : 25.5f;
                for (int z = -31; z <= 17; z += 12)
                {
                    Post(w,side*24,z,12);
                    w.Box(wall,7,z,wall+.5f,11.5f,z+10,side < 0 ? Teal : Oxide);
                    w.Box(wall,9.5f,z+1,wall+.5f,10.25f,z+9,Bone);
                    w.Box(wall,8.5f,z+1,wall+.5f,9,z+9,Iron);
                    w.Box(side*23-.5f,9.5f,z-.5f,side*23+.5f,11.5f,z+.5f,Steel);
                    for (int i = 0; i < 9; ++i)
                    {
                        float edge = side*(23-i*.5f);
                        w.Box(edge-.5f,8+i*.375f,z-.5f,edge+.5f,9+i*.375f,z+.5f,Oxide);
                    }
                    if (z < 17) w.Box(wall,6.5f,z,wall+.5f,7.25f,z+12,Iron);
                }
                float gallery = side<0 ? -26 : 21;
                w.Box(gallery,6,-33,gallery+5,6.5f,19,Steel);
                w.Box(gallery,11.5f,-34,gallery+5,12,21,Iron);
                for (int z = -32; z < 16; z += 4)
                {
                    w.Box(gallery,6.5f,z,gallery+.25f,7.5f,z+.25f,Ochre);
                    w.Box(gallery,7.25f,z,gallery+.25f,7.5f,z+4,Ochre);
                    w.Box(gallery+1,5.75f,z,gallery+4,6,z+.25f,Cold);
                }
            }
            // Long roof runway follows the eastern gantry. Clerestory openings keep
            // shafts of sunlight on the aprons and the first view open to the salt.
            w.Box(-23,11.5f,-34,-7,12,20,Oxide);
            w.Box(0,11.5f,-34,23,12,20,Steel);
            w.Box(-7,11.5f,-18,0,12,-9,Steel);
            w.Box(-7,11.5f,-37,0,12,-33,Iron);
            w.Box(-7,11.5f,-33,-5,12,-18,Steel);
            for (int z = -31; z <= 17; z += 12)
            {
                if (z != -19 && z != -31)
                {
                    w.Box(-24,10.75f,z-.5f,24,11.5f,z+.5f,Iron);
                    w.Box(-24,10.5f,z-.25f,24,10.75f,z+.25f,Oxide);
                }
                for (int x = -21; x <= 21; x += 7)
                    if (z != -19 && z != -31)
                        w.Box(x-1,10.25f,z-.25f,x+1,10.5f,z+.25f,Lamp);
                w.Box(5,11.75f,z-1,5.5f,12,z+2,Bone);
            }
            for (int i = 0; i < 28; ++i)
            {
                float z = -19-i*.5f, y = 5.25f+.25f*i;
                w.Box(-4,y-.5f,z-.5f,-1,y,z,Steel);
                w.Box(-4.25f,y-.5f,z-.5f,-4,y+.25f,z,Ochre);
            }
            w.Box(-9,4.5f,-19,-5,5,-18,Teal);
            for (int i = 0; i < 6; ++i)
            {
                float x = -10-i, y = 5.25f+i*.25f;
                w.Box(x,y-.5f,-17,x+1,y,-13,Teal);
            }
            w.Box(-21,6,-17,-15,6.5f,-13,Steel);
            w.Box(-4,11.5f,-34,-1,12,-33,Steel);
            // A missing extension of the west service deck gives a second way out.
            w.Box(-44,6,-8,-22,6.5f,-3,Iron);
            w.Box(-43,6.25f,-8,-42.5f,6.5f,-3,Safety);
            w.Box(-62,6,-8,-49,6.5f,-3,Steel);
            Post(w,-51,-5,6.5f);
            for (int i = 0; i < 26; ++i)
                w.Box(-63-i,5.75f-i*.25f,-8,-62-i,6.25f-i*.25f,-3,Iron);
            // A salvaged interchange still carries two tensioned cable runs.
            for (int x = -18; x <= 18; x += 36)
            {
                w.Box(x-.5f,12,11.5f,x+.5f,19,12.5f,Oxide);
                w.Box(x-1,18,11,x+1,19,13,Bone);
                w.Box(x-.25f,19,11.75f,x+.25f,19.25f,12.25f,Marker);
            }
            w.Box(-10,0,17,-9.5f,8,17.5f,Iron);
            w.Box(-10,7.5f,17,-9.5f,8.25f,17.5f,Bone);
        }

        static void Freight(VoxelBank w)
        {
            // Slatted freight shed at the rear, and a low bench with removable stock.
            w.Box(-25,0,-33,-22,6,-31,Teal);
            w.Box(-12,0,-34,-11,6,-19,Iron);
            w.Box(-24,5.5f,-34,-11,6,-19,Oxide);
            for (int i = 0; i < 6; ++i)
            {
                float x = -22+1.75f*i;
                w.Box(x,0,-19,x+1.5f,5.5f,-18.5f,i%2==0 ? Teal : Steel);
                w.Box(x,3.25f,-19,x+1.5f,3.75f,-18.5f,i%2==0 ? Cold : Iron);
            }
            for (int j = 0; j < 3; ++j)
            {
                float z = -5+4*j;
                for (int i = 0; i < 4; ++i)
                {
                    float y = i*.75f;
                    w.Box(-23,y,z,-21.5f,y+.25f,z+3.5f,Iron);
                    w.Box(-22.75f,y+.25f,z+.25f,-22,y+.75f,z+2,i%2==0 ? Bone : Oxide);
                    w.Box(-22.75f,y+.25f,z+2.5f,-22,y+.75f,z+3.25f,Ochre);
                }
                w.Box(-23.25f,0,z,-23,3,z+3.5f,Teal);
            }
            w.Box(-21,0,9,-19,1,16,Iron);
            w.Box(-21,1,9,-18.75f,1.25f,16,Bone);
            w.Box(-21,1,9,-20.75f,2.75f,16,Teal);
            w.Box(-21,2.25f,9.5f,-20.5f,2.5f,15.5f,Lamp);
            // Open hoist frame clear of Spar's steering sweep.
            Post(w,-19,2,9);
            Post(w,-9,2,9);
            w.Box(-20,8,1.25f,-8,9,2.75f,Ochre);
            w.Box(-15,7.25f,1,-13,8,3,Iron);
            w.Box(-14.25f,5.5f,1.75f,-14,7.25f,2,Iron);
            w.Box(-14.5f,5,1.5f,-13.75f,5.5f,2.25f,Safety);
            // The Breakwater can drive through the rack. Access to its waist is by stair.
            for (int x = 46; x <= 62; x += 16)
            for (int z = -6; z <= 26; z += 16)
                Post(w,x,z,12);
            w.Box(45,11.5f,-7,63,12,27,Oxide);
            for (int z = -6; z <= 26; z += 16)
                w.Box(45,10.75f,z-.5f,63,11.5f,z+.5f,Steel);
            w.Box(43,3.75f,7,49.5f,4.25f,13,Steel);
            w.Box(49,4,7,49.5f,4.25f,13,Safety);
            for (int i = 0; i < 17; ++i)
                w.Box(42.5f-i*.5f,3.5f-i*.25f,9,43-i*.5f,4-i*.25f,11,Steel);
        }

        static void Apron(VoxelBank w)
        {
            for (int i = 0; i < 5; ++i)
            {
                float x = (i&1) == 0 ? -2.5f : 0;
                w.Box(x,0,24+i*3,x+2.5f,.25f,24.75f+i*3,Steel);
                w.Box(x,0,24+i*3,x+.25f,.25f,24.75f+i*3,Safety);
            }
            // Two rail edges frame Kite's takeoff without a compulsory centre obstacle.
            for (int i = 0; i < 10; ++i)
            {
                float z = 22+i*1.25f, y = .25f+i*.25f;
                w.Box(13,0,z,21,y,z+1.25f,Iron);
                w.Box(13.5f,y-.25f,z,14,y,z+1.25f,Ochre);
                w.Box(20,y-.25f,z,20.5f,y,z+1.25f,Ochre);
            }
            for (int i = 0; i < 5; ++i)
                w.Box(-58-i*2,-.5f,-20,-56-i*2,.25f+.25f*i,-12,i%2==0 ? Steel : Iron);
            // Salvage partition, backed by an open lane. Only two shoes support its crossbeam.
            for (int x = -40; x <= -30; x += 10) Post(w,x,43,5);
            w.Box(-40,4.25f,42.5f,-30,5,43.5f,Safety);
            for (int x = -39; x < -30; x += 2)
                w.Box(x,0,42.75f,x+1.5f,4.25f,43.25f,x == -35 ? Bone : Oxide);
        }
    }
}

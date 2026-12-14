using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.Switchyard;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §3.2. The route shelves are cut into the sediment before baking the
    /// cliffs. Their bridges, piers and ramps are part of the same editable steel grid as home.</summary>
    internal static class Basin
    {
        internal static float Gorge(float z) => -542-39*Sin(.011f*z);
        internal static float WestRoad(float z) => Gorge(z)-149+128*Clamp01((z+541)/265);
        internal static float EastRoad(float z)
        {
            // Leave the floor in a shallow S. Pass outside the broken span's
            // eastern landing, keeping its low approach separate from the climb.
            float run=InverseLerp(-605,-215,z);
            float offset=77+54*Cos(run*4*PI);
            offset=Lerp(10,offset,SmoothStep(0,1,InverseLerp(-605,-523,z)));
            return Gorge(z)+Lerp(offset,124,Band(Abs(z+277),13,76));
        }

        internal static bool GorgeLane(float x,float z)
        {
            if (x> -290 || z< -635 || z> -182) return false;
            if (z> -562 && z< -270 && Abs(x-WestRoad(z))<10) return true;
            if (Abs(x-EastRoad(z))<13) return true;
            return z>=-449 && z< -275 && Abs(x-Gorge(z)+60)<4;
        }

        // Grade the landings after the outside lap shoulder. At the west
        // crest the driver turns through the saddle onto the high return.
        internal static float HighRoad(float x,float z,float ground)
        {
            if (x< -774 || x> -350 || z< -578 || z> -336) return ground;
            float span=Abs(z+380);
            float lane=-728-19*Band(span,12,139);
            float climb=Lerp(38.5f,44.75f,SmoothStep(0,1,InverseLerp(-541,-411,z)));
            float shelf=Band(Abs(x-lane),10,23)*Band(Abs(z+458),100,118);
            float turn=Band(Abs(x+716),18,33)*Band(Abs(z+557),9,16);
            float landing=Band(Abs(x+736),24,36)*Band(span,15,34);
            ground=Lerp(ground,climb,Max(shelf,Max(turn,landing)));
            ground=Lerp(ground,44.75f,Band(Abs(x+404),20,37)*Band(span,9,33));
            // Leave both the steel wearing surface and lower roads unobstructed.
            return Min(ground,Lerp(44.75f,80,SmoothStep(0,1,InverseLerp(8,19,span))));
        }

        internal static float Shelf(float x,float z,float ground)
        {
            if (x < -80 && Abs(z-65) < 31)
                ground *= 1-Band(Abs(z-65),8,28)*Band(Abs(x+150),20,60);
            if (x > 205 && x < 820)
            {
                float run = Abs(z+243-65*Sin(.014f*x));
                float grade = 16+14*Sin(.021f*x);
                ground = Lerp(ground,grade,Band(run,7,58)*Band(Abs(x-495),193,273));
            }
            if (x < -290 && z < -136 && z > -710)
            {
                float u = x-Gorge(z);
                float cross = Band(Abs(z+380),9,29);
                float rim = Band(Abs(Abs(u)-170),14,34);
                ground = Lerp(ground,44.5f,rim*cross);
                // Cut the switchbacks before the cliff masks, leaving a wider
                // lane on the outer turns and a level turnout at the west crest.
                float run = InverseLerp(-605,-215,z);
                float grade = Lerp(-33,43,run);
                float road = Band(Abs(x-EastRoad(z)),12,31)*Band(Abs(z+410),200,240);
                road *= 1-cross*.97f*rim;
                ground = Lerp(ground,grade,road);
                float drop = Clamp01((z+541)/265);
                float west=Band(Abs(x-WestRoad(z)),9,31);
                west*=z< -408 ? Band(-z-408,138,170) : Band(z+408,119,157);
                ground = Lerp(ground,42-75*drop,west);
                if (Abs(z+277)<37)
                    ground = Lerp(ground,-3,Band(Abs(Abs(u)-92),4,14)*Band(Abs(z+277),5,25));
            }
            // Level machine yard between the quarry approach and the drop to the Cut.
            if (x < -64 && x > -370)
            {
                float road = Abs(z+17+80*SmoothStep(0,1,InverseLerp(-64,-271,x)));
                ground = Lerp(ground,0,Band(road,10,43)*Band(Abs(x+213),123,150));
                ground = Lerp(ground,0,Band(Abs(z+103),41,74)*Band(Abs(x+302),54,74));
            }
            return ground;
        }

        static float Band(float distance,float flat,float edge) => 1-SmoothStep(0,1,InverseLerp(flat,edge,distance));

        internal static void Works(VoxelBank w)
        {
            Cut(w);
            Yard(w);
            Floodline(w);
            Waterworks.Build(w);
            Viaduct(w);
            ArchShelf(w);
            // A staggered line of surviving telegraph poles. Missing crossarms,
            // salt-bleached collars and lone reflectors lead the eye round the outside.
            for (int side = -1; side < 2; side += 2)
            for (int i = -11; i <= 11; i++)
            {
                int x = i*66;
                Guide(w,x,side*803,i+12);
                Guide(w,side*803,x,24-i);
            }
            for (int z = 322; z < 757; z += 41) Guide(w,14,z,z);
            for (int x = 236; x <= 719; x += 49)
                Guide(w,x,RoundToInt(-254+65*Sin(.014f*x)),x);
        }

        static void Guide(VoxelBank w,int x,int z,int n)
        {
            float y = Round(Sand.Bed(x,z)*4)*.25f;
            float h = y+(n%5 == 0 ? 7 : 1.75f+.5f*(n%2));
            w.Box(x,y-1,z,x+.5f,h,z+.5f,Iron);
            w.Box(x,h-1,z,x+.5f,h-.5f,z+.5f,Oxide);
            w.Box(x,h-.25f,z,x+.5f,h,z+.5f,n%3 == 0 ? Lamp : Bone);
            if (n%5 == 0) w.Box(x-1,h-.75f,z,x+1.5f,h-.5f,z+.5f,Steel);
        }

        static void Cut(VoxelBank w)
        {
            int x = RoundToInt(Gorge(-380));
            w.Box(x-172,43,-387,x+172,45,-373,Iron);
            w.Box(x-171,44.5f,-386,x+171,45,-374,Steel);
            for (int z = -386; z <= -374; z += 12)
            {
                w.Box(x-169,44.75f,z,x+169,45,z+.5f,Bone);
                for (int side = -1; side <= 1; side += 2)
                for (int j = 0; j < 3; ++j)
                {
                    int abutment = x+side*(41+44*j);
                    w.Box(abutment-1,-41,z-1,abutment+1,43,z+1,Iron);
                    w.Box(abutment-2,29,z-2,abutment+2,33,z+2,Oxide);
                    for (int i = 0; i < 13; ++i)
                    {
                        int a = abutment+side*i;
                        w.Box(a-1,30+i,z-.5f,a+1,31.5f+i,z+.5f,Steel);
                    }
                }
                for (int i = x-165; i < x+166; i += 12)
                {
                    w.Box(i,45,z,i+.5f,46,z+.5f,Oxide);
                    w.Box(i,46,z,i+.5f,46.25f,z+.5f,Lamp);
                }
            }
            // Broken lower bridge, with enough road along the floor to catch a miss.
            x = RoundToInt(Gorge(-277));
            w.Box(x-95,-4,-280,x-5,-2.5f,-274,Iron);
            w.Box(x+6,-4,-280,x+95,-2.5f,-274,Iron);
            for (int side = -1; side <= 1; side += 2)
            {
                int a = x+side*36;
                w.Box(a-1,-42,-278,a+1,-4,-276,Steel);
                w.Box(a-1,-9,-278,a+1,-7,-276,Ochre);
                int tip = x+side*7;
                w.Box(tip-1,-3,-280,tip+1,-2.5f,-274,Safety);
            }
            // The service gallery follows the lower bench inside the western cliff.
            for (int z = -448; z < -275; ++z)
            {
                int ledge = RoundToInt(Gorge(z))-61;
                // Rise over the west ramp. Keep the underside continuous
                // between adjacent treads and both approaches free of piers.
                float y=Max(-3,7.5f-.25f*Abs(z+381));
                w.Box(ledge,y-1,z,ledge+3,y,z+1,Steel);
                if (z%11 == 0 && Abs(ledge-WestRoad(z))>13)
                {
                    w.Box(ledge,-37,z,ledge+.75f,y,z+.75f,Iron);
                    w.Box(ledge,y,z,ledge+.5f,y+1,z+.5f,Ochre);
                }
            }
        }

        static void Yard(VoxelBank w)
        {
            // The Hanging Yard's suspended loading stage and crane. The stepped quarry
            // ramp carries a vehicle up from the east. The west end overlooks the gorge.
            w.Box(-343,15,-117,-285,16,-88,Iron);
            w.Box(-342,15.5f,-116,-286,16,-89,Steel);
            for (int x = -338; x < -286; x += 23)
            {
                for (int z = -115; z <= -91; z += 24)
                {
                    w.Box(x-1,-1,z-1,x+1,31,z+1,Iron);
                    w.Box(x-1.5f,20,z-1.5f,x+1.5f,23,z+1.5f,Oxide);
                    w.Box(x-1,31,z-1,x+1,32,z+1,Bone);
                }
                w.Box(x-1,28,-118,x+1,30,-85,Ochre);
                w.Box(x-.5f,26,-102,x+.5f,28,-100,Iron);
                w.Box(x-.25f,23,-101,x+.25f,26,-100.5f,Iron);
                w.Box(x-.5f,21.5f,-102,x+.5f,23,-100,Safety);
            }
            for (int i = 0; i < 64; ++i)
            {
                float y = 16-i*.25f;
                w.Box(-285+i,y-1,-107,-284+i,y,-97,Steel);
                if (i%10 == 0) w.Box(-285+i,-2,-106,-284+i,y,-105,Iron);
                w.Box(-285+i,y-.25f,-107,-284+i,y,-106.5f,Ochre);
            }
            for (int i = 0; i < 7; ++i)
            {
                int x = -331+i*5;
                w.Box(x,0,-111,x+2,.25f*(1+i%4),-103,Iron);
                w.Box(x+2,0,-102,x+4,.25f*(1+(i+2)%4),-96,Steel);
            }
        }

        static void Floodline(VoxelBank w)
        {
            // An old octagonal cistern, breached on the side of the causeway.
            const int X = -333, Z = 485;
            for (int z = -22; z <= 22; ++z)
            for (int x = -22; x <= 22; ++x)
            {
                float r = Max(Abs(x),Abs(z))+.41f*Min(Abs(x),Abs(z));
                if (r > 22 || r < 20 || (x > 0 && Abs(z)<7)) continue;
                // Two narrow breaks in the shell leave the inspection landings clear.
                if (Abs(x)<=15 && z>=-16 && z< -11) continue;
                float top = z < -9 && x > 6 ? 10 : 24;
                w.Box(X+x,-6,Z+z,X+x+1,top,Z+z+1,Teal);
                w.Box(X+x,top-5,Z+z,X+x+1,top-3,Z+z+1,Bone);
                w.Box(X+x,top-1,Z+z,X+x+1,top,Z+z+1,Oxide);
            }
            w.Box(-313,-3,482,-183,.25f,488,Steel);
            for (int x = -310; x <= -185; x += 10)
            {
                w.Box(x,.25f,482,x+.5f,1.25f,482.5f,Steel);
                w.Box(x,1.25f,482,x+.5f,1.5f,482.5f,Cold);
            }
            w.Box(-275,.25f,488,-271,.5f,588,Iron);
            for (int z = 492; z < 586; z += 8)
            {
                w.Box(-275,-5,z,-274,1.5f,z+1,Steel);
                w.Box(-275,1,z,-274,1.5f,z+1,Ochre);
            }
        }

        static void ArchShelf(VoxelBank w)
        {
            // The old survey line climbs from the western scrub, crosses over the natural
            // arch and descends towards the second tunnel. Both roadways below remain open.
            w.Box(-30,29.5f,61,31,30,69,Steel);
            for (int i = 0; i < 120; ++i)
            {
                float y = 30-i*.25f;
                w.Box(-31-i,y-.75f,61,-30-i,y,69,Iron);
                w.Box(23,y-.75f,69+i,31,y,70+i,Iron);
                if (i%10 != 0) continue;
                w.Box(-31-i,-15,61,-30-i,y,62,Steel);
                w.Box(30,-11,69+i,31,y,70+i,Steel);
                w.Box(-31-i,y,61,-30-i,y+.5f,62,Ochre);
                w.Box(30,y,69+i,31,y+.5f,70+i,Ochre);
            }
            for (int i = 0; i < 17; ++i)
                w.Box(-26+i*3,29.75f,61,-25+i*3,30,61.5f,Bone);
        }

        static void Viaduct(VoxelBank w)
        {
            // The broken interchange reads on the left from the start rail.
            for (int x = -236; x <= -80; x += 26)
            {
                float h = x == -132 ? 11 : 31;
                w.Box(x-2,-28,148,x+2,h,154,Iron);
                w.Box(x-3,h-6,147,x+3,h-3,155,Oxide);
                if (h < 31) continue;
                w.Box(x-14,h-1,145,x+14,h+1,157,Steel);
                w.Box(x-14,h,145,x+14,h+1,146,Bone);
                w.Box(x-1,h+1,145,x,h+2,146,Marker);
            }
        }
    }
}

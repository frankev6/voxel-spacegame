using UnityEngine;
using static Game.App.Drywake.Switchyard;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 WLD-021. Four successive shorelines around one working tide gauge.
    /// The water under the lowest dock and orchard belongs to the Floodline channel.</summary>
    internal sealed class HighWaterMark
    {
        const int X = -525, Z = 475;
        internal static readonly Vector3 Leak = new(X-6.125f,2.125f,Z-3.375f);
        internal static readonly Vector3 Seal = new(X-65,3.15f,Z+6);
        internal static readonly Vector3 Exit = new(X-111,15.15f,Z+6);
        readonly VoxelBank works;

        HighWaterMark(VoxelBank bank) => works = bank;

        internal static void Build(RockBeds beds,VoxelBank works)
        {
            Caldera(beds);
            GardenVault(beds);
            var site = new HighWaterMark(works);
            site.Spillway();
            site.Spiral();
            site.Ports();
            site.Staff();
            site.Diversion();
            site.Orchard();
        }

        void Box(float x,float y,float z,float endX,float top,float endZ,byte paint) =>
            works.Box(x+X,y,z+Z,endX+X,top,endZ+Z,paint);

        static void Caldera(RockBeds beds)
        {
            // Keep the hollow open down to the real sediment. Long runs through
            // the central courses, short overhanging runs at the exposed edges.
            for (int j=-150;j<150;j++)
            for (int i=-150;i<150;i++)
            {
                float x=.5f*i+.25f,z=.5f*j+.25f;
                float r=Sqrt(x*x+z*z);
                if (r<60 || r>75) continue;
                float fracture=Badlands.Noise(i>>2,j>>2);
                float ridge=3*Sin(.17f*x+.09f*z)+2*Cos(.36f*z-.12f*x);
                float rim=68+ridge+7*Sin(.073f*z-.106f*x)+6*fracture;
                float inner=63+ridge*.31f+fracture;
                float outer=70+ridge*.47f+fracture*2;
                if (r<inner-4.5f || r>outer+1.5f) continue;
                bool mouth=z<0 && Abs(x)<7;
                bool passage=x<0 && Abs(z-6)<3.5f;
                int lo=passage ? 13 : -9;
                int hi=RoundToInt(2*rim);
                if (mouth)
                {
                    beds.Add(X*2+i,Z*2+j,-9,102);
                    lo=142;
                    hi=Max(hi,153);
                }
                if (r>=inner && r<=outer)
                {
                    beds.Add(X*2+i,Z*2+j,lo,hi);
                    continue;
                }
                // Each old waterline left a shelf of hard salt. Give the
                // surviving parts a shared horizontal bed and a broken lip.
                if (r<inner)
                {
                    for (int n=0;n<13;n++)
                    {
                        float wave=Sin(.083f*x+.105f*z+2.4f*n);
                        float edge=Badlands.Noise((i>>3)-5*n,(j>>3)+n);
                        float shelf=n%4==0 ? 3.5f : 1.65f;
                        if (r<inner-shelf-.83f*wave-2*edge) continue;
                        int y=11*n+RoundToInt(2*wave+fracture+edge);
                        int height=n%4==0 ? 5 : 3;
                        beds.Add(X*2+i,Z*2+j,Max(lo,y),Min(hi,y+height));
                    }
                    continue;
                }
                float extent=r-outer;
                for (int y=lo;y<hi;y+=11)
                    if (.7f+1.6f*Badlands.Noise((i>>3)+(j>>3),y)>extent)
                        beds.Add(X*2+i,Z*2+j,y,Min(y+11,hi));
            }
            // Thin salt at the bend. The two gates can be cut in either order.
            for (int j=5;j<19;j++)
            for (int i=-131;i< -129;i++) beds.Add(X*2+i,Z*2+j,-9,14);
        }

        static void GardenVault(RockBeds beds)
        {
            for (int j=-28;j<52;j++)
            for (int i=-223;i< -132;i++)
            {
                float x=i*.5f+.25f,z=j*.5f+.25f;
                float edge=Abs(z-6);
                float chip=Badlands.Noise(i>>2,j>>2);
                float radius=Max(Abs(x+90),edge)+.2f*Min(Abs(x+90),edge);
                if (radius>21+chip && edge>5 && x> -74) continue;
                if (edge>18+2*chip) continue;
                int top=RoundToInt(39+3*chip+3*Cos(.39f*z));
                int low=RoundToInt(32+3*chip+2*Sin(.4f*x));
                float relief=1.7f*Sin(.4f*x+Sign(z-6))+.8f*Cos(.83f*x);
                if (edge>14+chip+relief || x< -108 || (x> -74 && edge>=3.5f)) low=-9;
                else if (edge>9+relief && x< -74)
                {
                    low-=RoundToInt((edge-9-relief)*1.55f);
                    beds.Add(X*2+i,Z*2+j,-9,RoundToInt((edge-9-relief)*1.25f));
                }
                if (x> -74 && edge<3.5f) low=13;
                // Root shaft at the western end. Its crust sits above a shelf,
                // so cutting through it cannot drop a player into an abyss.
                if (x< -107 && edge<3)
                {
                    beds.Add(X*2+i,Z*2+j,-9,26);
                    low=x< -110.5f ? 26 : 34;
                }
                if (Abs(z-6+.21f*(x+89))<1.5f+chip && Abs(x+89)<11) continue;
                beds.Add(X*2+i,Z*2+j,low,top);
            }
            for (int j=-8;j<32;j++)
            for (int i=-245;i< -223;i++)
            {
                float side=Abs(j-12);
                int h=26-2*Max(0,-i-233)-Max(0,RoundToInt(.9f*(side-7)));
                beds.Add(X*2+i,Z*2+j,-9,h);
            }
        }

        // Rasterise the approach in road coordinates. A quarter-metre rise
        // always has at least three cells of run, even around the inside bend.
        const float Radius = 30, Straight = 157, Arc = Radius*PI*.75f;
        static float Grade(float distance) => Lerp(-3,61,Clamp01(distance/(Straight+Arc+44)));

        void Spillway()
        {
            for (int j=-568;j< -32;j++)
            for (int i=-24;i<680;i++)
            {
                float x=i*.25f+.125f,z=j*.25f+.125f;
                float dx=x-30,dz=z+104;
                float lateral,travel;
                if (dx+dz>=0 && x>10)
                {
                    lateral=(dx-dz)*.70710678f-Radius;
                    travel=Straight-(dx+dz)*.70710678f;
                }
                else if (dz<0)
                {
                    lateral=Sqrt(dx*dx+dz*dz)-Radius;
                    travel=Straight+Radius*(-Atan2(dz,dx)-PI*.25f);
                }
                else
                {
                    lateral=-x;
                    travel=Straight+Arc+dz;
                }
                if (Abs(lateral)>5.5f || travel<0 || travel>Straight+Arc+48) continue;
                DeckCell(i,j,Grade(travel),lateral,travel);
            }
            for (int d=8;d<270;d+=14)
            {
                float a=PI*.25f+Clamp((d-Straight)/Radius,0,PI*.75f);
                float u=Max(0,Straight-d)*.70710678f;
                for (int side=-1;side<=1;side+=2)
                {
                    float x=30+(Radius+side*5)*Cos(a)+u;
                    float z=-104-(Radius+side*5)*Sin(a)+u+Max(0,d-Straight-Arc);
                    Pier(x,Grade(d),z,side==1?Lamp:Cold);
                }
            }
            for (int side=-1;side<=1;side+=2)
            {
                float x=side*6;
                Box(x-.5f,-4,-78,x+.5f,72,-76,Teal);
                Box(x-.5f,62,-78.5f,x+.5f,68,-78,Lamp);
            }
            Box(-7,69,-78,7,72,-76,Oxide);
            for (int i=-6;i<7;i+=2) Box(i,70,-78.25f,i+1,71,-78,Bone);
        }

        void DeckCell(int i,int j,float y,float offset,float distance)
        {
            int h=RoundToInt(4*y);
            bool edge=Abs(offset)>4.65f;
            byte paint=edge ? (FloorToInt(distance/3)%2==0?Bone:Oxide) :
                Abs(offset)<.16f && distance%6<3 ? Ochre :
                (FloorToInt(distance/4)%2==0 ? Steel : Teal);
            works.Column(X*4+i,Z*4+j,h-2,h,paint);
        }

        void Pier(float x,float y,float z,byte light)
        {
            Box(x-.375f,-4,z-.375f,x+.375f,y+.75f,z+.375f,Iron);
            Box(x-.5f,y-2,z-.5f,x+.5f,y-.75f,z+.5f,Oxide);
            Box(x-.25f,y+.75f,z-.25f,x+.25f,y+1.25f,z+.25f,light);
        }

        static float Drop(float angle)
        {
            float stage=angle*(1.5f/PI);
            float n=Floor(stage);
            return 61-20*(n+InverseLerp(.085f,.915f,stage-n));
        }

        void Spiral()
        {
            for (int j=-240;j<240;j++)
            for (int i=-240;i<240;i++)
            {
                float x=i*.25f+.125f,z=j*.25f+.125f;
                float r=Sqrt(x*x+z*z);
                if (Abs(r-54)>5.5f) continue;
                float a=Atan2(x,-z);
                if (a<0) a+=2*PI;
                DeckCell(i,j,Drop(a),r-54,a*54);
            }
            for (int i=1;i<48;i++)
            {
                if (i==35) continue;
                float a=i*PI/24;
                float r=i%2==0 ? 59 : 49;
                Pier(r*Sin(a),Drop(a),-r*Cos(a),Lamp);
            }
            // Level return aprons overlap at the same bearing, sixty metres apart.
            foreach (int y in new[] {1,61})
            {
                Box(-9,y-.75f,-60,9,y,-42,Steel);
                Box(-9,y-.25f,-42.5f,9,y,-42,Ochre);
                for (int x=-8;x<=8;x+=4)
                    Box(x,y-.25f,-49,x+.5f,y,-44,Bone);
            }
            for (int s=-1;s<=1;s+=2)
            {
                Pier(s*8,61,-43,Lamp);
                Pier(s*8,61,-59,Cold);
            }
        }

        void Ports()
        {
            // At the rim a boom still holds a boat in the air. Deeper
            // down, identical loading frames stand over empty slips.
            Box(-32,60,-47,-8,61,-34,Teal);
            Box(-29,60,-52,-8,61,-46,Steel);
            House(-24,61,-44);
            Crane(-18,61,-36);
            Box(-18.25f,59,-24.25f,-17.75f,71,-23.75f,Iron);
            Boat(-18,58,-24,false);
            for (int s=-1;s<=1;s+=2)
            {
                Pier(-22+s*7,61,-35,Lamp);
                Pier(-20+s*6,61,-39,Lamp);
                float y=s>0 ? 41 : 21;
                float x=39*s;
                Box(x-7,y-1,16,x+7,y,32,Teal);
                Box(x-6,y-.25f,17,x+6,y,31,Steel);
                for (int j=-1;j<=1;j++)
                {
                    float u=x+j*5;
                    Pier(u-8*s,y,32,Lamp);
                    Pier(u,y,16,Lamp);
                    // Mooring fingers hang above the receding brine.
                    float a=u-s*9;
                    Box(Min(a,u),y-.5f,16+j*5,Max(a,u),y,18+j*5,Ochre);
                    Box(a-.25f,y-12,16+j*5,a+.25f,y+1,16.5f+j*5,Iron);
                    Box(a-.25f,y+1,16+j*5,a+.25f,y+1.5f,16.5f+j*5,Lamp);
                    Boat(a+s*5,y-1,14+j*5,false);
                }
                House(x-9*s,y,27);
                Crane(x-3*s,y,19);
                // Return catwalks stay well inside the tyre line.
                Box(x-1.5f,y-.5f,-8,x+1.5f,y,16,Iron);
                for (int n=-8;n<16;n+=6)
                    Pier(x+s*1.25f,y,n,Lamp);
                House(x,y,-8);
            }
            // The fourth dock has the same spacing, down to the mooring
            // lamps. Its missing boats are on the far side of the wall.
            Box(-3,.5f,-45,3,1,-4,Steel);
            Box(-8,.5f,-7,8,1,-4,Teal);
            for (int i=-40;i<=-12;i+=7)
            {
                Box(-14,.5f,i,14,1,i+1.5f,Ochre);
                for (int s=-1;s<=1;s+=2)
                {
                    Pier(13*s,1,i,Lamp);
                    Pier(3*s,1,i,Cold);
                }
            }
            House(10,1,-40);
        }

        void House(float x,float y,float z)
        {
            // Open front, windowed workshop with a short return wall.
            Box(x-6,y-.5f,z-1,x+6,y,z+5,Teal);
            Box(x-6,y,z+4,x+6,y+6,z+4.5f,Teal);
            for (int s=-1;s<=1;s+=2)
                Box(x+5.5f*s-.25f,y,z,x+5.5f*s+.25f,y+6,z+4,Iron);
            Box(x-6,y+5,z,x+6,y+6,z+5,Oxide);
            Box(x-6,y+3,z,x+6,y+5,z+.5f,Teal);
            for (int k=-5;k<6;k+=2)
                Box(x+k,y+3.25f,z-.25f,x+k+1.5f,y+4.5f,z,k==1?Cold:Lamp);
            Box(x-5,y+6,z+2,x-2,y+7,z+4,Steel);
            Box(x+1,y,z+2,x+5,y+1,z+4,Ochre);
        }

        void Crane(float x,float y,float z)
        {
            Box(x-1.5f,y,z-1.5f,x+1.5f,y+2,z+1.5f,Iron);
            Box(x-.75f,y+2,z-.75f,x+.75f,y+11,z+.75f,Oxide);
            Box(x-1,y+10,z-4,x+1,y+11,z+13,Ochre);
            Box(x-1,y+9,z-4,x+1,y+10,z-1,Iron);
            Box(x-.5f,y+10,z+13,x+.5f,y+11,z+14,Lamp);
            for (int j=0;j<8;j++)
                Box(x-.5f,y+11+j*.5f,z+10-1.5f*j,x+.5f,y+11.75f+j*.5f,z+12-1.5f*j,Iron);
            Box(x-.5f,y+11,z-.5f,x+.5f,y+15,z+.5f,Iron);
        }

        void Boat(float x,float y,float z,bool planter)
        {
            // Overlapping courses form a shallow V, with the two end
            // frames raked above the gunwales and a recessed cargo bed.
            for (int layer=0;layer<5;layer++)
            {
                float w=.75f+.25f*layer,l=3.25f+.5f*layer;
                float h=y+layer*.5f;
                byte paint=layer==4 ? Bone : layer==3 ? Teal : layer==1 ? Ochre : Oxide;
                if (layer==0 || (planter && layer==3))
                    Box(x-l,h,z-w,x+l,h+.5f,z+w,planter?Iron:paint);
                for (int s=-1;s<=1;s+=2)
                {
                    Box(x-l,h,z+s*w-.25f,x+l,h+.5f,z+s*w+.25f,paint);
                    Box(x+s*l-.5f,h,z-w,x+s*l+.5f,h+.5f,z+w,paint);
                }
            }
            for (int j=-4;j<=4;j+=2)
                Box(x+j,y+2.25f,z-2,x+j+.25f,y+2.5f,z+2,planter?Iron:Ochre);
        }

        void Staff()
        {
            // A hollow red spine carries the same four numbers on both
            // faces. No label, decal or separate collision approximation.
            for (int s=-1;s<=1;s+=2)
            {
                Box(4*s-.5f,-3,-1.5f,4*s+.5f,73,1.5f,Iron);
                Box(-4,-3,s*1.25f-.25f,4,72,s*1.25f+.25f,Oxide);
                Box(4*s-.25f,1,-1.75f,4*s+.25f,72,-1.5f,Teal);
                Box(-4,72,-1.5f,4,73,1.5f,Lamp);
                for (int y=1;y<72;y++)
                {
                    float l=y%5==0 ? 1.5f : .75f;
                    Box(s>0?-3.75f:3.75f-l,y,s*1.75f-.25f,s>0?-3.75f+l:3.75f,y+.25f,s*1.75f+.25f,Bone);
                }
                for (int n=0;n<4;n++)
                {
                    int mask=n switch { 0=>0b010_110_010_010_111, 1=>0b111_001_111_100_111,
                        2=>0b111_001_111_001_111, _=>0b101_101_111_001_001 };
                    float y=57-17*n;
                    Box(-4,y-3,s*1.75f-.25f,4,y-2.5f,s*1.75f+.25f,Ochre);
                    for (int k=0;k<15;k++)
                    {
                        if ((mask&(1<<(14-k)))==0) continue;
                        float x=-s*(k%3-1)*1.5f;
                        float h=y+2*(4-k/3);
                        Box(x-.75f,h,s*1.75f-.25f,x+.75f,h+2,s*1.75f+.25f,Bone);
                    }
                }
            }
        }

        void Diversion()
        {
            // Two empty mains, with a much smaller copper line tapping one.
            // Leave the core open at the broken end so it reads as a pipe.
            for (int k=0;k<=1;k++)
            {
                int z=k*3;
                Box(-6,-1,z-1,-4,43-8*k,z+1,Teal);
                Box(-30,0,z-1,-5,.5f,z+1,Iron);
                Box(-30,1.75f,z-1,-5,2.25f,z+1,Teal);
                for (int s=-1;s<=1;s+=2)
                    Box(-30,.5f,z+s-.25f,-5,1.75f,z+s+.25f,Teal);
                for (int h=3;h<=35-8*k;h+=6)
                    Box(-6.25f,h,z-1.25f,-3.75f,h+.5f,z+1.25f,Bone);
                for (int x=-29;x<=-8;x+=5)
                    Box(x,0,z-1.25f,x+.5f,2.5f,z+1.25f,Steel);
            }
            Box(-5.5f,6,-3.5f,-5,6.5f,-1,Copper);
            Box(-5.5f,2,-3.5f,-5,6.5f,-3,Copper);
            Box(-32,2,-3.5f,-5,2.5f,-3,Copper);
            Box(-6.25f,2,-3.5f,-6,2.75f,-3,Bone);
            Box(-32,2,-3.5f,-31.5f,2.5f,8,Copper);
            Box(-63.75f,2,7.5f,-31.5f,2.5f,8,Copper);
            for (int x=-10;x> -63;x-=5)
            {
                float z=x> -32 ? -3.25f : 7.75f;
                Box(x,-2,z-.25f,x+.25f,2,z+.25f,Iron);
                Box(x,1.75f,z-.5f,x+.5f,2.75f,z+.5f,x%2==0?Bone:Teal);
                Box(x,2.75f,z-.25f,x+.25f,3,z+.25f,Cold);
            }
            // A deep sill preserves a crossing if the cut nicks the top grating.
            // The amber salt mark is just over two metres above the walkway.
            Box(-69,-1,4.5f,-61,1,7.5f,Steel);
            Box(-64.5f,3,5.5f,-64.25f,3.5f,6.5f,Ochre);
            Box(-34,.5f,-7,-7,1,-4,Steel);
            Box(-35,.5f,-7,-32,1,7,Steel);
            Box(-62,.5f,4.5f,-34,1,7.5f,Teal);
            for (int i=0;i<5;i++)
            {
                Pier(-12-i*5,1,-6.75f,Lamp);
                Pier(-37-i*6,1,4.75f,Lamp);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float z=6+s*2.5f;
                Box(-65.5f,-1,z-.25f,-64,6,z+.25f,Iron);
                for (int y=1;y<6;y+=2)
                    Box(-64,y,z-.25f,-63.75f,y+1,z+.25f,Bone);
                Box(-64,5,z-.25f,-63.75f,5.5f,z+.25f,Cold);
            }
        }

        void Orchard()
        {
            // The line reappears on the other side, feeding paired skiffs
            // through the edge of a landing where the water can be seen.
            Box(-106,.5f,4.5f,-68,1,7.5f,Ochre);
            Box(-102,1.25f,7.5f,-66,1.5f,7.75f,Copper);
            for (int i=0;i<18;i++)
            {
                int x=-69-2*i;
                Box(x,.75f,4.5f,x+.25f,1,7.5f,Iron);
                Box(x,-2,7.5f,x+.25f,1.25f,7.75f,Teal);
                if (i%2==0) Pier(x,1,4.5f,Lamp);
            }
            for (int j=0;j<3;j++)
            for (int s=-1;s<=1;s+=2)
            {
                float x=-78-j*11.5f,z=6+s*5.75f;
                Boat(x,-.5f,z,true);
                Box(x-.25f,.25f,Min(z,6),x+.25f,.5f,Max(z,6),Copper);
                Box(x-.25f,.5f,Min(z,6+s*1.5f),x+.25f,1.75f,Max(z,6+s*1.5f),Copper);
                int seed=j*7+s;
                Tree(x,1.5f,z,seed);
                if (s<0 || j==1) Tree(x+2.75f,1.5f,z-1,seed+4);
                else
                {
                    for (int k=1;k<10;k++)
                    {
                        float u=x+1+k*.25f;
                        float h=2.75f+Badlands.Noise(k,seed);
                        Box(u,1.75f,z-.75f,u+.25f,h,z+.25f,k%3==0?Lime:Leaf);
                    }
                }
                // Shoots, fresh fruit and hanging roots interrupt the
                // regular shape of the repurposed rowboat.
                for (int k=0;k<19;k++)
                {
                    float u=x-4.5f+k*.5f;
                    float v=z-s*1.5f;
                    float h=2.5f+Badlands.Noise(k,seed);
                    if (h<=2.25f) continue;
                    Box(u,2,v,u+.5f,h,v+.5f,k%2==0?Leaf:Lime);
                    if (k%4==0) Box(u,.5f,v-s*.25f,u+.25f,h,v-s*.25f+.25f,Leaf);
                }
                // Lamp strings suspended across the channel from tree
                // supports, each sagging by a full metre at midspan.
                Box(x-3,-1,z-.25f,x-2.5f,10.75f,z+.25f,Iron);
                for (int k=0;k<12;k++)
                {
                    float h=7.5f+j*.5f+Floor(k*k/18f)*.25f;
                    Box(x-3,h,6+s*k*.5f-.25f,x-2.75f,h+.5f,6+s*k*.5f+.25f,Iron);
                    if (k%4==1 && (s>0 || k>1))
                        Box(x-3.25f,h-.5f,6+s*k*.5f-.25f,x-2.75f,h,6+s*k*.5f+.25f,Lamp);
                }
            }
            // Ascend along the back wall in three four-metre jet hops.
            // Each shelf is wide enough to land and recharge the pack.
            for (int i=0;i<4;i++)
            {
                float y=1+4*i,z=i==1? -3:i==2? 1:6;
                float x=i==1? -105:-106;
                Box(x-2,y-.5f,z-2,x+2,y,z+2,Teal);
                Box(x-2,y-.25f,z-2,x+2,y,z-1.75f,Ochre);
                Pier(x+1.75f,y,z-1.75f,Lamp);
            }
            Box(-111,12.5f,4,-106,13,8,Steel);
            Box(-110.5f,13,8,-104,13.25f,8.25f,Copper);
            for (int i=0;i<56;i++)
            {
                int x=-116+i%4;
                float z=6+(i%2==0?1:-1)*(2.5f+.25f*(i/8));
                float h=14+Badlands.Noise(i,2)*2;
                Box(x-.25f,12,z,x,h,z+.25f,Leaf);
                Box(x-.25f,h,z,x,h+.5f,z+.25f,Lime);
            }
        }

        void Tree(float x,float y,float z,int seed)
        {
            float rise=5+2*Badlands.Noise(seed,1);
            float bend=Sin(seed)*.75f;
            for (int k=0;k<6;k++)
            {
                float u=x+bend*k*.25f;
                float w=k<2?.5f:.375f;
                Box(u-w,y+k*.5f,z-w,u+w,y+k*.5f+.75f,z+w,Iron);
            }
            for (int i=0;i<8;i++)
            {
                float a=i*2.4f+seed;
                float u=2.25f*Sin(a),v=1.5f*Cos(a);
                float h=y+rise+(i-3)*.5f+Badlands.Noise(seed,i);
                for (int k=0;k<=5;k++)
                {
                    float f=k*.2f;
                    float px=x+bend+u*f,pz=z+v*f;
                    float b=Lerp(y+2,h,f);
                    Box(px-.375f,b-.625f,pz-.375f,px+.375f,b+.625f,pz+.375f,Iron);
                }
                float cx=x+bend+u,cz=z+v;
                byte leaf=i%3==0?Lime:Leaf;
                Box(cx-1,h-.5f,cz-1,cx+1.25f,h+.5f,cz+1,leaf);
                for (int k=0;k<6;k++)
                {
                    float px=cx+Badlands.Noise(i*9+k,seed)*2.5f;
                    float pz=cz+Badlands.Noise(seed,i*7-k)*2;
                    float b=h+Badlands.Noise(k,i)*1.25f;
                    Box(px-.625f,b-.375f,pz-.5f,px+.625f,b+.875f,pz+.5f,k%4==0?Lime:leaf);
                }
                float drop=.75f+.25f*(i%3);
                Box(cx-.25f,h-drop,cz-.25f,cx+.25f,h,cz+.25f,Leaf);
                Box(cx-.25f,h-drop-.5f,cz-.25f,cx+.25f,h-drop,cz+.25f,i%2==0?Ochre:Copper);
            }
        }
    }
}

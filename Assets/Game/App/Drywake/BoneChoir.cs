using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.Switchyard;

namespace Game.App.Drywake
{
    // SPEC-94 WLD-021. The approach follows +Z out of the wind bowl. All heights
    // are in the valley datum. The quiet line down the middle runs under the skull.
    internal static class BoneChoir
    {
        const int X=480, Floor=24, Z=426;
        const byte Ivory=20, Pearl=21, Root=22, Crust=23;

        internal static Vector3 Stage => new(X-3.5f,31,Z-1);
        internal static Vector3 Shelf => new(X-3,34,Z+24);
        internal static Vector3 Horn(int i) => i switch
        {
            0 => new Vector3(X-8,36,Z+6),
            1 => new Vector3(X,32.5f,Z+6),
            _ => new Vector3(X+8,36,Z+4)
        };
        internal static Vector3 Plug => Horn(2)+.5f*Vector3.forward;

        internal static Vector3 Post(int i)
        {
            float x=X+6.5f+Round(3*Sin(i))* .25f;
            float z=327+9*i;
            return new Vector3(x,Round(Sand.Bed(x,z)*4)*.25f+4.5f,z);
        }

        internal static Color32 Fossil(byte tint) => tint switch
        {
            Ivory => new Color32(248,222,162,6),
            Pearl => new Color32(255,238,198,6),
            Root => new Color32(187,129,90,6),
            _ => new Color32(208,157,117,6)
        };

        internal static float Grade(float x,float z,float ground)
        {
            if (z<=228 || z>=609 || Abs(x-X)>=111) return ground;
            float u=x-X;
            float width=SmoothStep(28,66,InverseLerp(440,480,z));
            float edge=SmoothStep(0,1,InverseLerp(228,319,z))*SmoothStep(0,1,InverseLerp(609,528,z))*
                SmoothStep(0,1,InverseLerp(111,width,Abs(u)));
            // A low wave between the arches, a level chamber and a scalloped lee
            // behind the head. Blend both ends back onto the natural dune cap.
            float approach=1.44f*Sin(.109f*(z-322)+.018f*u)+.72f*Sin(.182f*z+.14f*u);
            float lee=1.53f*Sin(.113f*z+.035f*u)+.87f*Sin(.071f*u+.046f*z);
            return Lerp(ground,Floor+approach*SmoothStep(0,1,InverseLerp(402,385,z))+
                lee*SmoothStep(0,1,InverseLerp(452,469,z)),edge);
        }

        internal static void Build(VoxelBank stone,VoxelBank works)
        {
            for (int i=0;i<12;i++) Arch(stone,i);
            Vault(stone);
            for (int i=0;i<9;i++) Beacon(works,i);
            Platforms(works);
            for (int i=0;i<3;i++) HornMouth(works,Horn(i),2.5f+.75f*i);
            Intake(stone);
        }

        static float Square(float v) => v*v;

        // Half-metre elliptical courses. Sweeping the near and far ribs in
        // opposite directions leaves glimpses of sky through their joined tips.
        static void Arch(VoxelBank stone,int i)
        {
            float centre=Round(3*Sin(i*.42f))*.5f;
            float height=19+4.5f*Sin(.44f*i)+(i%4==1?4:0);
            float span=Max(10,.59f*height);
            float z=331+6*i;
            for (int j=-7;j<2*height+4;j++)
            {
                float y=.5f*j+.25f, t=y/height;
                float radius=1.19f+1.27f*Exp(-Square((t-.18f)*5))+.16f*Cos(1.4f*y);
                for (int k=-40;k<40;k++)
                {
                    float x=.5f*k+.25f-centre;
                    bool broken=i==2 && x>0 || (i==4 || i==7) && x<0;
                    if (broken && y>8+.46f*Sin(k)) continue;
                    float u=Abs(x)/(span+1.6f*Sin(PI*t));
                    float d=span*(Sqrt(u*u+t*t)-1);
                    if (Abs(d)>radius+.18f) continue;
                    float sweep=(.42f-t)*3.2f*Clamp(x/4,-1,1);
                    float r=radius+.16f*Sin(.77f*k+.56f*j);
                    int half=RoundToInt(1.75f*Sqrt(Max(0,r*r-d*d)));
                    if (half==0) continue;
                    int mid=RoundToInt((z+sweep)*2);
                    byte tint=(i%3==0 || d<-.72f*radius) ? Pearl : Ivory;
                    stone.Box(X+k*.5f,Floor+.5f*j,.5f*(mid-half),
                        X+k*.5f+.5f,Floor+.5f*j+.5f,.5f*(mid+half),tint);
                }
            }
            // Vertebral stumps jut out of the west shoulder.
            float baseY=Sand.Bed(X-7,z)-1.5f;
            for (int k=0;k<8;k++)
            {
                float y=baseY+2.75f+.52f*Sin(.8f*k);
                stone.Box(X-9,baseY,z-2+.5f*k,X-5.5f,y,z-1.5f+.5f*k,k%4==0?Pearl:Ivory);
                stone.Box(X-9.5f,baseY,z-2+.5f*k,X-8,y+.75f,z-1.5f+.5f*k,Root);
            }
        }

        static void Vault(VoxelBank stone)
        {
            // Hollow cranium. Cut the drive-through, both orbital windows and a
            // high oculus directly into the same mask the cutter will encounter.
            for (int i=-48;i<48;i++)
            for (int j=-3;j<54;j++)
            {
                float x=i*.5f+.25f, y=j*.5f+.25f;
                float cross=Square(x/23)+Square((y-8)/18);
                if (cross>=1.03f) continue;
                float eye=Square((Abs(x)-10)/7.5f)+Square((y-12)/8);
                for (int k=-42;k<42;k++)
                {
                    float z=k*.5f+.25f;
                    float f=cross+Square(z/20);
                    if (f>=1.03f || f<.79f+.027f*Sin(x+z*.23f)+.02f*Cos(y*.83f)) continue;
                    if (z<0 && Square(x/10)+Square(y/15)<1) continue;
                    if (z>0 && (eye<1 || (Abs(x)<6.5f && y<15))) continue;
                    if (y>17 && Square(x/5)+Square((z+2)/6)<1) continue;
                    byte tint=y<1 || f<.83f ? Root : f>.98f ? Pearl : Ivory;
                    stone.Column(2*X+i,2*Z+k,2*Floor+j,2*Floor+j+1,tint);
                }
            }
        }

        static void Beacon(VoxelBank works,int i)
        {
            Vector3 p=Post(i);
            float x=p.x, y=p.y, z=p.z+.5f;
            works.Box(x-.25f,y-5,z-.25f,x+.25f,y+.5f,z+.25f,Iron);
            for (int k=0;k<7;k++)
                works.Box(x-.25f,y-4.5f+k*.25f,z-.25f,x+.25f,y-4.25f+k*.25f,z+.25f,k%2==0?Oxide:Bone);
            works.Box(x-.5f,y-1.5f,z-.5f,x+.5f,y+.5f,z+.5f,Oxide);
            works.Box(x-.25f,y-1.25f,z-.5f,x+.25f,y+.25f,z-.25f,Rubber);
            for (int k=0;k<3;k++)
                works.Box(x-.25f,y-.5f*k,z-.5f,x+.25f,y+.25f-.5f*k,z-.25f,k==2?Teal:Cold);
            if (i==0) return;
            var prev=Post(i-1)+.5f*Vector3.forward;
            for (int k=0;k<36;k++)
            {
                float t=(k+.5f)/36;
                float h=Round((Lerp(prev.y,y,t)-4.2f*t*(1-t))*4)*.25f;
                float u=Round(Lerp(prev.x,x,t)*4)*.25f;
                works.Box(u-.25f,h-.25f,prev.z+.25f*k,u+.25f,h+.25f,prev.z+.25f*k+.25f,Iron);
            }
        }

        static void Platforms(VoxelBank works)
        {
            // Two short burns from the sand to the stage. The left-hand bridge
            // threads the space between the two small horns and reaches the eyes.
            Deck(-5,-20,27,6,4);
            Deck(-3.5f,-10,31,11,4);
            Deck(-4.5f,3,33,11,2);
            Deck(-3,16,34,11,4);
            works.Box(X-11,30.5f,Z-4,X+11,31,Z-2,Steel);
            for (int i=-10;i<=10;i++)
                works.Box(X+i,30.75f,Z-4,X+i+.5f,31,Z-3.75f,i%3==0?Lamp:Oxide);
            foreach (int x in new[]{-11,-6,11,14})
            {
                int lo=x==-6? -3:3;
                works.Box(X+x-.25f,Floor-.5f,Z+lo,X+x+.25f,45,Z+lo+.5f,Iron);
                works.Box(X+x-.25f,Floor-.5f,Z+11,X+x+.25f,45,Z+11.5f,Iron);
                for (int y=25;y<=45;y+=4)
                {
                    works.Box(X+x-.25f,y,Z+lo,X+x+.25f,y+.25f,Z+11,Oxide);
                    for (int k=0;k<16;k++)
                    {
                        float z=Z+lo+.25f*k*(11-lo)/4;
                        works.Box(X+x-.25f,y+.25f*k,z,X+x,y+.5f+.25f*k,z+1,Steel);
                    }
                }
            }
            // Sling both ends of the crosswalk. Leave six metres of headroom
            // over the sand for a return through the open snout.
            for (int side=-1;side<=1;side+=2)
            {
                float x=X+10*side;
                works.Box(x,Floor-.5f,Z-4,x+.5f,31,Z-2,Iron);
                works.Box(x,43,Z-3,x+.5f,43.5f,Z+4,Iron);
                works.Box(x,31,Z-3,x+.5f,43,Z-2.5f,Oxide);
            }
            works.Box(X-11,43,Z+3,X+11,43.5f,Z+3.5f,Iron);
            for (int k=-44;k<=44;k++)
            {
                float y=40+Round(3*Square(k/44f)*4)*.25f;
                works.Box(X+.25f*k,y,Z+3,X+.25f*k+.25f,y+.5f,Z+3.25f,Rubber);
            }

            void Deck(float dx,int dz,float y,int length,float width)
            {
                float x=X+dx, z=Z+dz;
                works.Box(x-width/2,y-.5f,z,x+width/2,y,z+length,Teal);
                for (int j=0;j<length;j++)
                    works.Box(x-width/2,y-.25f,z+j,x+width/2,y,z+j+.25f,Steel);
                for (int side=-1;side<=1;side+=2)
                {
                    float edge=x+side*(width/2-.25f);
                    works.Box(edge-.25f,y-.5f,z,edge+.25f,y,z+length,Oxide);
                    for (int j=0;j<length;j+=2)
                        works.Box(edge-.25f,y-.25f,z+j,edge+.25f,y,z+j+.25f,dz>0?Cold:Lamp);
                    if (side==1 && dz!= -20) continue;
                    for (int j=1;j<length;j+=length-3)
                        works.Box(edge-.25f,Floor-.5f,z+j,edge+.25f,y-.5f,z+j+.5f,Iron);
                }
            }
        }

        static void HornMouth(VoxelBank works,Vector3 mouth,float radius)
        {
            // The stave bore narrows to a luminous grille. Keep real air behind
            // the lip so a sight line through the cone hits the salt plug first.
            float x=mouth.x, y=mouth.y, z=mouth.z;
            for (int j=0;j<24;j++)
            {
                float t=j/24f;
                float r=.75f+(radius-.75f)*Pow(1-t,3);
                float inner=j<15 ? r-.36f : 0;
                int bound=CeilToInt(r*4)+1;
                for (int a=-bound;a<bound;a++)
                for (int b=-bound;b<bound;b++)
                {
                    float u=(a+.5f)*.25f, v=(b+.5f)*.25f;
                    float d=Sqrt(u*u+v*v);
                    if (d>r+.21f || d<inner && j!=14) continue;
                    float phase=Atan2(u,v);
                    byte tint=j==14 ? (d>.51f?Cold:a%2==0?Steel:Rubber) :
                        j==0 ? (Cos(12*phase)>.1f?Lamp:Safety) :
                        j>12 || j%6==0 ? Iron : Cos(5*phase)>.72f?Oxide:Ochre;
                    int h=RoundToInt(y*4)+b;
                    works.Column(RoundToInt(x*4)+a,RoundToInt(z*4)+j,h,h+1,tint);
                }
            }
            works.Box(x-.5f,y-.5f,z+6,x+.5f,y+.5f,z+12,Iron);
            if (mouth.x==X)
            {
                // Hang the middle horn above the lane.
                works.Box(x-.5f,y,z+8,x+.5f,43.5f,z+9,Iron);
                works.Box(X-11,43,Z+11,X+11,43.5f,Z+11.5f,Iron);
                works.Box(x-.5f,43,Z+11,x+.5f,43.5f,z+9,Iron);
            }
            else works.Box(x-.5f,Floor-.5f,z+8,x+.5f,y,z+9,Oxide);
        }

        static void Intake(VoxelBank stone)
        {
            Vector3 p=Plug;
            stone.Box(p.x-.5f,Floor-.5f,p.z-.5f,p.x+.5f,p.y-2,p.z+.5f,Root);
            for (int i=-6;i<6;i++)
            for (int j=-6;j<6;j++)
            {
                float r=Square(i+.5f)+Square(j+.5f);
                if (r>35) continue;
                byte tint=r>26 ? Root : (i+j)%4==0 ? Pearl : Crust;
                stone.Box(p.x+.5f*i,p.y+.5f*j,p.z-.5f,p.x+.5f*i+.5f,p.y+.5f*j+.5f,p.z+.5f,tint);
            }
        }
    }
}

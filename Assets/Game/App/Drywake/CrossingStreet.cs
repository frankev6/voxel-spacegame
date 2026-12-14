using static Game.App.Drywake.Switchyard;
using static Game.App.Drywake.LastCrossing;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 WLD-021. X is the line of travel. Z is the long axis of the street.
    /// Coordinates aboard are local, both quays and the cliff sockets stay in world space.</summary>
    internal static class CrossingStreet
    {
        internal static void Street(VoxelBank w)
        {
            w.Box(-7,-.5f,-15,7,0,15,Steel);
            for (int z=-15;z<15;z+=3)
            {
                w.Box(-7,-1,z,7,-.5f,z+.5f,Iron);
                w.Box(-7,-.25f,z,7,0,z+.25f,Iron);
                w.Box(-7,-.25f,z, -6.5f,0,z+1,Safety);
                w.Box(6.5f,-.25f,z,7,0,z+1,Safety);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x=5.5f*s,z=14.5f*s;
                w.Box(x-.25f,-2.5f,-15,x+.25f,-2,15,Oxide);
                w.Box(-6,-2.5f,z-.25f,6,-2,z+.25f,Iron);
                for (int j=0;j<60;++j)
                {
                    float y=-2+.25f*Abs(j%12-6);
                    w.Box(x-.25f,y-.25f,-15+j*.5f,x+.25f,y+.25f,-14.5f+j*.5f,Steel);
                }
                for (int t=-1;t<=1;t+=2)
                {
                    float rail=t*14.5f;
                    w.Box(x-.25f,-2,rail-.25f,x+.25f,14.5f,rail+.25f,Iron);
                    w.Box(x-.5f,13.5f,rail-.5f,x+.5f,14.75f,rail+.5f,Oxide);
                    w.Box(x-.5f,13.75f,rail-.5f,x+.5f,14,rail+.5f,Bone);
                    w.Box(x-.25f,-1,rail-.5f,x+.25f,0,rail+.5f,Marker);
                }
                w.Box(-5.5f,10,z-.25f,5.5f,10.5f,z+.25f,Oxide);
                w.Box(-7,-.25f,s*3.5f,7,0,s*3.5f+.25f,Bone);
                House(w,s,-11.75f,2,s>0 ? Ochre : Teal);
                House(w,s,-6.75f,s>0 ? 1 : 2,s>0 ? Oxide : Bone);
                House(w,s,11.75f,2,s>0 ? Teal : Bone);
            }
            House(w,-1,6.75f,2,Oxide);
            House(w,1,6.75f,1,Bone,true);
            // Hand-painted squares lead from the vehicle lane onto the school awning.
            for (int i=0;i<6;++i)
            {
                float z=.25f+i;
                if (i%3==1)
                {
                    Square(w,-1,0,z);
                    Square(w,0,0,z);
                }
                else Square(w,-.5f,0,z);
            }
            w.Box(.5f,0,6.25f,2,.25f,7.75f,Teal);
            Square(w,.5f,.25f,6.5f);
            Square(w,1,2.5f,6.5f);
            Square(w,2.25f,3.25f,6.5f);
            w.Box(2,3,9.25f,7,3.25f,10.5f,Teal);
            Mural(w,6.75f,3.25f,7,true);
            w.Box(6,3.25f,8,6.5f,3.75f,8.5f,Oxide);
            w.Box(6,3.25f,8.75f,6.5f,3.5f,9,Bone);
            for (int i=0;i<3;++i)
            {
                float z=i==0 ? -8 : i==1 ? -5.5f : 12;
                w.Box(-2.25f,5,z,2.25f,5.25f,z+.25f,Iron);
                for (int j=0;j<3;++j)
                {
                    float x=-2+j*1.5f;
                    w.Box(x,4-j%2*.5f,z,x+1,5,z+.25f,j==i ? Oxide : j==0 ? Ochre : Bone);
                    w.Box(x,4.5f,z,x+1,4.75f,z+.25f,Teal);
                }
            }
        }

        static void House(VoxelBank w,int side,float z,int storeys,byte paint,bool school=false)
        {
            // The narrow house leaves a drying terrace next to the school.
            // Keep the entire mural in view, including the sun above the paint tins.
            bool narrow=side>0 && z>10;
            float Along(float a) => narrow ? 12.375f+.75f*a : z+a;
            void Panel(float x,float y,float a,float end,float top,float b,byte tint) =>
                w.Box(side>0 ? x : -end,y,Along(a),side>0 ? end : -x,top,Along(b),tint);
            for (int f=0;f<storeys;++f)
            {
                float y=f*3;
                Panel(6.5f,y,-2.5f,6.75f,y+3,2.5f,paint);
                Panel(2,y,-2.5f,6.75f,y+3,-2.25f,paint);
                Panel(2,y,2.25f,6.75f,y+3,2.5f,paint);
                Panel(2,y,-2.5f,2.25f,y+3,-1.75f,paint);
                Panel(2,y,-.5f,2.25f,y+3,2.5f,paint);
                Panel(2,y+2.25f,-2,2.25f,y+3,0,paint);
                Panel(2,y+2.75f,-2.5f,6.75f,y+3,2.5f,Iron);
                Panel(1.75f,y,-2.25f,2,y+2.25f,-1.75f,Oxide);
                Panel(1.75f,y+2.25f,-1.75f,2,y+2.5f,-1.25f,Lamp);
                Panel(2,y+.75f,0,2.25f,y+2,2,Rubber);
                for (int i=0;i<2;++i)
                {
                    Panel(2,y+1,.25f+i,2.25f,y+1.75f,1+i,i==f ? Lamp : Teal);
                    float a=-2.25f+i*2.25f;
                    bool lit=(i==f) != (Abs(z)>10);
                    Panel(6.5f,y+.75f,a,6.75f,y+2.25f,a+2,Rubber);
                    Panel(6.5f,y+1,a+.25f,6.75f,y+2,a+1.75f,lit ? Lamp : Teal);
                    Panel(6.5f,y+1,a+1,6.75f,y+2,a+1.25f,Iron);
                    Panel(6.75f,y+.75f,a,7,y+1,a+2,Bone);
                    Panel(6.75f,y+2,a,7,y+2.25f,a+2,Iron);
                    if (!lit)
                    {
                        Panel(6.75f,y+1,a+.25f,7,y+1.25f,a+1.5f,Leaf);
                        Panel(6.75f,y+1.25f,a+.75f,7,y+1.5f,a+1,Lime);
                    }
                }
                // Shuttered gable ends face the vehicle lane. Narrow, dark casements
                // break up the light at night. The school repeats the painted summit.
                if (z==6.75f)
                {
                    Panel(2,y,-2.5f,6.75f,y+.5f,-2.25f,school ? Teal : Iron);
                    Panel(2.25f,y,-2.75f,2.5f,y+3,-2.5f,Iron);
                    Panel(6.25f,y,-2.75f,6.5f,y+3,-2.5f,Iron);
                    if (school)
                    {
                        Panel(3,y+.5f,-2.5f,5.75f,y+2.75f,-2.25f,Teal);
                        Panel(3.25f,y+2,-2.5f,3.75f,y+2.5f,-2.25f,Safety);
                        for (int i=0;i<5;++i)
                        {
                            float band=y+.75f+i*.25f;
                            Panel(3.25f+.25f*i,band,-2.75f,5.5f-.25f*i,band+.25f,-2.5f,i>=3 ? Bone : Oxide);
                        }
                        Panel(3,y+.5f,-2.75f,5.75f,y+.75f,-2.5f,Leaf);
                        Panel(2.75f,y+2.75f,-2.75f,6,y+3,-2.5f,Ochre);
                    }
                    else
                    {
                        Panel(3,y+.75f,-2.5f,5.75f,y+2.5f,-2.25f,Rubber);
                        for (int i=0;i<3;++i)
                        {
                            float a=3.25f+i*.75f;
                            Panel(a,y+1,-2.5f,a+.5f,y+2.25f,-2.25f,i==f ? Lamp : Teal);
                            Panel(a,y+1.75f,-2.5f,a+.5f,y+2,-2.25f,Iron);
                        }
                        Panel(2.5f,y+.75f,-2.75f,3,y+2.5f,-2.5f,Ochre);
                        Panel(5.75f,y+.75f,-2.75f,6.25f,y+2.5f,-2.5f,Ochre);
                        Panel(3,y+2.5f,-3,5.75f,y+2.75f,-2.5f,Bone);
                        Panel(3,y+.5f,-3,5.75f,y+.75f,-2.5f,Steel);
                        Panel(3.25f,y+.75f,-3,4.25f,y+1,-2.5f,Copper);
                        Panel(3.5f,y+1,-3,4,y+1.25f,-2.5f,Leaf);
                        Panel(3.75f,y+1.25f,-3,4,y+1.5f,-2.5f,Lime);
                    }
                }
                Panel(1.5f,y+.5f,1,2,y+1,2,Oxide);
                Panel(1.5f,y+1,1.25f,2,y+1.25f,2,Leaf);
                Panel(4.75f,y,-2,6.5f,y+.5f,-1,Teal);
                Panel(5,y+.5f,-1.75f,5.75f,y+.75f,-1.25f,Bone);
                for (int i=0;i<9;++i)
                    Panel(1,y+2.25f,-2.25f+i*.5f,2,y+2.5f,-1.75f+i*.5f,i%2==0 ? Ochre : Bone);
                if (f==0) continue;
                Panel(1,y-.25f,-2.5f,2,y,2.5f,Steel);
                Panel(1,y,-2.25f,1.25f,y+1,-2,Iron);
                Panel(1,y,2,1.25f,y+1,2.25f,Iron);
                Panel(1,y+.75f,-2,1.25f,y+1,2,Oxide);
            }
            float h=storeys*3;
            Panel(2,h,-2.5f,6.75f,h+.25f,2.5f,school ? Teal : Steel);
            if (school) return;
            for (int i=0;i<5;++i)
            {
                float a=2.5f-i*.5f, y=h+.25f+i*.25f;
                Panel(1.5f,y,-a,7,y+.25f,a,i%2==0 ? Iron : Steel);
                Panel(1.5f,y,-a,1.75f,y+.25f,a,Bone);
            }
            Panel(4,h,-2,4.5f,h+2,-1.5f,Iron);
            Panel(4,h+2,-2,4.5f,h+2.25f,-1.5f,Oxide);
        }

        static void Square(VoxelBank w,float x,float y,float z)
        {
            w.Box(x,y-.25f,z,x+1,y,z+1,Bone);
            w.Box(x+.25f,y-.25f,z+.25f,x+.75f,y,z+.75f,Ochre);
        }

        // Two 14 x 11 quarter-cell paintings meet in projection at the far stop.
        static void Mural(VoxelBank w,float x,float y,float z,bool left)
        {
            for (int i=0;i<14;++i)
            for (int j=0;j<11;++j)
            {
                byte tint=Teal;
                if (left && (i-9)*(i-9)+(j-8)*(j-8)<=4) tint=Safety;
                if (!left && (j==8 && i>=6 && i<13 || j==9 && i>=8 && i<11)) tint=Bone;
                int slope=9-(i*3+1)/4;
                if (j<=slope) tint=j>=6 ? Bone : Oxide;
                if (j<=2-i%6/3) tint=Leaf;
                int house=i%5;
                if (j>=1 && j<=2 && house>=1 && house<=3) tint=house==2 && j==1 ? Iron : Bone;
                if (j==3 && house>=1 && house<=3 || j==4 && house==2) tint=Ochre;
                float a=z+(left ? i : -i-1)*.25f;
                w.Box(x,y+.25f*j,a,x+.25f,y+.25f*j+.25f,a+.25f,tint);
            }
        }

        internal static void Shores(VoxelBank w,VoxelBank stone)
        {
            // The crest of the west switchback stays open underneath the launch shelf.
            for (int i=0;i<32;++i)
            {
                float x=-730+i, y=42.25f+i*.25f;
                w.Box(x,y-.5f,Z-5,x+1,y,Z+5,Steel);
                w.Box(x,y-.25f,Z-5,x+1,y,Z-4.5f,Safety);
                w.Box(x,y-.25f,Z+4.5f,x+1,y,Z+5,Safety);
            }
            w.Box(-698,49.5f,Z-5,-656,50,Z+5,Steel);
            w.Box(-678,49,Z-17,-656,50,Z+17,Steel);
            w.Box(-486,49,Z-17,-461,50,Z+17,Steel);
            for (int s=-1;s<=1;s+=2)
            {
                float z=Z+14.5f*s;
                Tower(w,-662,z);
                Tower(w,-476,z);
                w.Box(-662,64.75f,z-.25f,-476,65.25f,z+.25f,Iron);
                w.Box(-662,67,z-.25f,-476,67.25f,z+.25f,Oxide);
                for (int x=-662;x<-476;x+=12)
                {
                    w.Box(x,65,z-.25f,x+.25f,67,z+.25f,Steel);
                    w.Box(x,64.5f,z-.25f,x+.5f,64.75f,z+.25f,Lamp);
                }
                foreach (int x in new[]{-658,-485})
                {
                    float a=Z+4*s;
                    w.Box(x,50,a-.75f,x+1,51.75f,a+.75f,Oxide);
                    w.Box(x,51,a-.75f,x+1,51.25f,a+.75f,Bone);
                    w.Box(x,51.75f,a-.5f,x+1,52,a+.5f,Marker);
                }
                for (int x=-696;x<-656;x+=4)
                    w.Box(x,49.75f,Z+3*s,x+2.5f,50,Z+3*s+.25f,Bone);
            }
            ReturnRoad(w);
            Berths(w,stone);
            // The same six brackets are already under the player's feet at home.
            Bolts(w,0,5,-15);
        }

        static void Tower(VoxelBank w,int x,float z)
        {
            float bottom=Floor(Sand.Bed(x,z))-3;
            for (int s=-1;s<=1;s+=2)
            {
                float a=x+s*2;
                w.Box(a-.5f,bottom,z-.5f,a+.5f,70,z+.5f,Oxide);
                w.Box(a-.5f,63,z-.5f,a+.5f,64,z+.5f,Bone);
                w.Box(a-.5f,68,z-.5f,a+.5f,69,z+.5f,Bone);
                w.Box(a-.25f,70,z-.25f,a+.25f,70.5f,z+.25f,Marker);
            }
            for (int y=69;y>bottom;y-=5)
            {
                w.Box(x-2,y,z-.5f,x+2,y+.5f,z+.5f,Iron);
                for (int i=0;i<8;++i)
                {
                    float a=x-2+(y%2==1 ? i : 7-i)*.5f;
                    w.Box(a,y-4.5f+i*.5f,z-.25f,a+.5f,y-3.5f+i*.5f,z+.25f,Oxide);
                }
            }
        }

        static void ReturnRoad(VoxelBank w)
        {
            // A catch net of steel grating leads onto the lower maintenance road.
            // The road climbs outside the swept volume of the carriages at each end.
            w.Box(-656,38,Z-6,-590,38.5f,Z+7,Iron);
            w.Box(-656,38,Z-13,-486,38.5f,Z-5,Steel);
            w.Box(-486,38,Z-13,-475,38.5f,Z-5,Steel);
            for (int x=-654;x<-486;x+=8)
            {
                w.Box(x,38.25f,Z-13,x+4,38.5f,Z-12.5f,Safety);
                w.Box(x,38.5f,Z-13,x+.5f,39.5f,Z-12.5f,Oxide);
                w.Box(x,39.5f,Z-13,x+.5f,39.75f,Z-12.5f,Lamp);
                w.Box(x,37.5f,Z-13,x+.5f,38,Z-5,Iron);
                if ((x+654)%32!=0) continue;
                w.Box(x,37.5f,Z-16,x+.5f,38,Z-13,Iron);
                w.Box(x,37.5f,Z-16,x+.5f,65,Z-15.75f,Iron);
                w.Box(x,65,Z-16,x+.5f,65.25f,Z-14.5f,Iron);
            }
            // Openings through the quays receive two walkable return staircases.
            for (int i=0;i<46;++i)
            {
                float y=38.75f+i*.25f;
                for (int s=-1;s<=1;s+=2)
                {
                    float x=s<0 ? -633.5f-i*.5f : -509+i*.5f;
                    w.Box(x,y-.5f,Z-12,x+.5f,y,Z-7,Steel);
                    w.Box(x,y-.25f,Z-12,x+.5f,y,Z-11.5f,Ochre);
                }
            }
            // The steps and roadway share a solid edge, even after a cut nearby.
            w.Box(-658,49.5f,Z-12,-656,50,Z-7,Steel);
            w.Box(-486,49.5f,Z-12,-484,50,Z-7,Steel);
            w.Box(-657,38,Z-6,-656,49,Z-5,Iron);
            w.Box(-486,38,Z-6,-485,49,Z-5,Iron);
        }

        static void Berths(VoxelBank w,VoxelBank stone)
        {
            // A stepped wall of bedded stone with empty, house-sized recesses.
            // Keep the receiving gallery open right through to the remaining room.
            for (int i=-3;i<=3;++i)
            {
                int z=(int)Z+i*5;
                int count=5-Abs(i)/2+(i==1 ? 1 : 0);
                for (int j=0;j<10;++j)
                {
                    float a=z-2.5f+j*.5f;
                    int h=50+count*6+2+(int)(3*Badlands.Noise(i,j/3));
                    float baseY=Floor(Sand.Bed(-460,a))-3;
                    stone.Box(-462,baseY,a,-452,h,a+.5f);
                    stone.Box(-467,baseY,a,-462,49,a+.5f);
                    stone.Box(-462,49,a,-461,50,a+.5f);
                }
                for (int row=0;row<count;++row)
                    Socket(w,z,50+6*row,i==0 && row==1);
            }
            w.Box(-486,52.75f,Z+2,-469,53.25f,Z+13,Teal);
            w.Box(-486,52.75f,Z+1,-479,53.25f,Z+2,Safety);
            w.Box(-471.5f,52.75f,Z,-469,53.25f,Z+2,Teal);
            Mural(w,-486,53.25f,Z+7,false);
            for (int i=0;i<13;++i)
            {
                float y=50.25f+.25f*i;
                w.Box(-478+i*.5f,y-.5f,Z,-477.5f+i*.5f,y,Z+2,Steel);
            }
            for (int i=0;i<11;++i)
            {
                float y=53.5f+.25f*i;
                w.Box(-475,y-.5f,Z+9-i*.5f,-471,y,Z+9.5f-i*.5f,Steel);
                w.Box(-475,y-.25f,Z+9-i*.5f,-474.5f,y,Z+9.5f-i*.5f,Ochre);
            }
            w.Box(-475,55.5f,Z-2,-466,56,Z+4,Steel);
            w.Box(-472,50,Z+3,-471,56,Z+4,Oxide);
            w.Box(-480,50,Z+8,-479,53,Z+9,Iron);
        }

        static void Socket(VoxelBank w,int z,int y,bool lit)
        {
            w.Box(-467,y-.25f,z-2.5f,-462,y,z+2.5f,Steel);
            Bolts(w,-464.5f,y,z);
            for (int s=-1;s<=1;s+=2)
            {
                float a=z+(s<0 ? -2.5f : 2.25f);
                w.Box(-467,y,a,-462,y+5.75f,a+.25f,Iron);
                w.Box(-467,y+3,a,-466,y+3.5f,a+.25f,Oxide);
            }
            for (int j=0;j<5;++j)
            {
                float a=.5f*j,b=y+4.5f+.25f*j;
                w.Box(-467,b,z-2.5f+a,-462,b+.25f,z+2.5f-a,Iron);
                w.Box(-467,b,z-2.5f+a,-466.75f,b+.25f,z+2.5f-a,Bone);
            }
            if (!lit) return;
            w.Box(-466.75f,y,z-2.25f,-466.5f,y+3.5f,z-1,Teal);
            w.Box(-466.75f,y,z+1,-466.5f,y+3.5f,z+2.25f,Teal);
            w.Box(-466.75f,y+2.75f,z-2.25f,-466.5f,y+3.5f,z+2.25f,Lamp);
            w.Box(-462.5f,y+1,z-2,-462,y+2.5f,z+2,Lamp);
            w.Box(-463,y,z-1.5f,-462.5f,y+1,z+1.5f,Oxide);
            // A child's model of the same street under the last working light.
            w.Box(-465,y,z+1.5f,-463,y+.75f,z+2,Teal);
            for (int i=0;i<3;++i)
            {
                float x=-465+i*.75f;
                w.Box(x,y+.75f,z+1.5f,x+.5f,y+1.25f,z+2,Bone);
                w.Box(x,y+1.25f,z+1.5f,x+.25f,y+1.5f,z+2,Ochre);
            }
        }

        static void Bolts(VoxelBank w,float x,float y,float z)
        {
            for (int i=-1;i<=1;++i)
            for (int s=-1;s<=1;s+=2)
            {
                float a=x+i*1.75f,b=z+s*1.75f;
                w.Box(a-.5f,y-.25f,b-.5f,a+.5f,y,b+.5f,Ochre);
                w.Box(a-.25f,y-.25f,b-.25f,a+.25f,y,b+.25f,Rubber);
            }
        }
    }
}

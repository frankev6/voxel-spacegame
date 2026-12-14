using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    internal sealed partial class Badlands
    {
        static float Ease(float start,float end,float value) => SmoothStep(0,1,InverseLerp(start,end,value));

        internal void Populate()
        {
            dunes ??= ownedDunes;
            var beds = new RockBeds();
            EastGate(beds);
            Vault(beds,8,65,6,26,32);
            Vault(beds,0,260,43,42,47);
            Mesa(beds,28,68,10,15,41);
            Mesa(beds,-23,70,9,14,35);
            Mesa(beds,38,221,18,19,46);
            Mesa(beds,-34,219,16,21,53);
            Mesa(beds,-43,292,16,18,44);
            Mesa(beds,38,301,23,25,71);
            Mesa(beds,-103,150,16,24,52);
            Mesa(beds,-107,331,22,17,47);
            Mesa(beds,-65,-88,15,23,32);
            Mesa(beds,99,-185,24,17,52);
            Mesa(beds,204,-43,22,12,23,Relief.Bench);
            // A split crest above the crawler. The low shelf runs north,
            // clear of the broken crane, its locker and the quarry ramp.
            Mesa(beds,-295,-69,11,12,24,Relief.Fork);
            Mesa(beds,-297,-59,12,14,12,Relief.Bench);
            Mesa(beds,-351,-126,18,16,64,Relief.Fin);
            for (int i = 0; i < 7; ++i)
            {
                float z = -570+i*67;
                float x = -542-39*Sin(z*.011f);
                Mesa(beds,x-92,z,18,20+3*(i%3),55+40*Noise(i,5),(Relief)(i%4));
                Mesa(beds,x+91,z+7,16,27,46+32*Noise(i,1),(Relief)((i+1)%4));
            }
            for (int i = 0; i < 9; ++i)
            {
                float x = -650+150*i;
                float height = i==6 ? 36 : 58+55*Noise(i,15);
                Mesa(beds,x,-695+43*Noise(i,7),22+9*(i%4),20,height,(Relief)((i+2)%4));
                if (i%3 != 0)
                    Mesa(beds,686+60*Noise(i,2),x,20,20+12*(i%3),71+63*Noise(i,17),(Relief)(i%4));
            }
            Mesa(beds,348,261,23,48,57);
            Mesa(beds,377,314,19,24,79);
            Mesa(beds,341,-89,21,24,69);
            Mesa(beds,149,562,28,16,58);
            Mesa(beds,-641,679,28,19,77);
            HighWaterMark.Build(beds,works);
            beds.Bake(this);
            Basin.Works(works);
            BoneChoir.Build(stone,works);
            // A level deck across the cut above the tunnel, with separate approach roads.
            works.Box(-48,26,254,48,26.5f,266);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 106; ++i)
            {
                float x = side == 1 ? 48+i : -49-i;
                float y = 26.5f-.25f*i;
                works.Box(x,Max(-.5f,y-1),254,x+1,y,266);
                if (i%12 == 0)
                {
                    works.Box(x,-.5f,254,x+1,y,255);
                    works.Box(x,-.5f,265,x+1,y,266);
                }
            }
            Switchyard.Foundations(works);
            MarketWalk.BlockOut(stalls);
            Crossing.Build(works,stone);
            LostFreight.Build(works);
            Sounding.Build(stone,works);
            stone.Flush();
            works.Flush();
        }

        void Vault(RockBeds beds, int centre, int z0, int halfDepth, int top, int width)
        {
            for (int x = -width*2; x < width*2; x++)
            {
                float lateral = x * Cell;
                float lip = 2*Sin(.42f*lateral) + Noise(x>>2,z0)*3;
                float ledge = halfDepth > 20 ? 7 : 3;
                for (int z = -2*halfDepth-32; z <= 2*halfDepth+32; z++)
                {
                    float bend = lateral + 1.4f*Sin(z*.15f);
                    if (halfDepth > 20 && bend<0) bend *= 1-.28f*Ease(-6,51,z);
                    float edge = Abs(z*Cell) - halfDepth - lip;
                    if (edge > ledge+1.5f) continue;
                    float cap = top + 4*Sin(.27f*bend) + .37f*Abs(bend) + 2*Cos(z*.16f) + 6*Noise(x>>3,z>>3) + Noise(x,z);
                    float a = bend/16;
                    float roof = 5 + 12*Sqrt(Max(0,1-a*a)) + Sin(z*.31f) + Noise(x>>1,z>>2)*2;
                    if (Abs(bend) > 15.6f + Noise(x>>2,z>>2)*1.3f) roof = -14;
                    float branch=Abs(z*.5f-11-.24f*lateral);
                    // Correlated strata make the front and the inside of the vault step back by different amounts.
                    if (halfDepth > 20)
                    {
                        // A side cut opens east to the sky, then dives back under the cap.
                        if (lateral > 4 && branch < 6) roof = Max(roof,11-branch*.37f);
                        if ((lateral-27)*(lateral-27)+branch*branch < 26) continue;
                        float crossing = Abs(z*.5f);
                        cap = Lerp(26,cap,Ease(7,12,crossing));
                    }
                    if (halfDepth < 20 && Abs(z*Cell) < 4.5f) cap = Min(cap,29.5f);
                    // Give the descending steel stair the same headroom through
                    // the arch itself as on the neighbouring mesa.
                    if (halfDepth<20 && x+2*centre>=46 && x+2*centre<62 && z>=8)
                        cap=Min(cap,29.5f-.125f*(z-8));
                    int hi = CeilToInt(cap*2);
                    int lo = FloorToInt(roof*2);
                    for (int layer = lo >> 2; layer <= hi >> 2; ++layer)
                    {
                        float shelf = ledge*(.52f*Sin(layer*1.47f+.058f*x)+Noise(x>>3,layer)*.78f);
                        if (edge > shelf + Noise(x,layer)*.84f) continue;
                        if (lo < 0 && Abs(bend) < 18+Noise(layer,x>>3)*2 && layer < 6 && Abs(bend)<15+Sin(layer*1.34f)) continue;
                        // Softer bands in the eastern tunnel wall weather
                        // back from the harder capping stone. Carve only into
                        // existing stone so the road and skylight stay clear.
                        if (halfDepth>20 && lateral>14 && branch>=6 && branch<8.5f && layer>=0 && layer<5)
                        {
                            float lipWidth=6.67f+.63f*Sin(layer*2.4f+lateral*.34f)+Noise(x>>2,layer);
                            for (int y=4*layer;y<4*layer+4;y++)
                            {
                                float notch=y%4==2 ? .58f : -.13f;
                                if (y==0 || branch>lipWidth+notch+.32f*Noise(x,y))
                                    beds.Add(x+2*centre,z+2*z0,Max(lo,y),Min(hi,y+1));
                            }
                            continue;
                        }
                        beds.Add(x+2*centre,z+2*z0,Max(lo,4*layer),Min(hi,4*layer+4));
                    }
                }
            }
        }

        enum Relief { Fork, Bench, Fin, Table }

        // Shape the high beds inside the footprint. A cleft reaches down to a
        // common plinth, a bench steps back, and a fin erodes on one flank.
        static float Skyline(Relief shape,float u,float v,float joint)
        {
            float seam=.14f*joint+.16f*v;
            float cross=Abs(v+.17f*u);
            switch (shape)
            {
                case Relief.Fork:
                    float cleft=Max(0,.27f-Abs(u+seam));
                    float cap=u+seam<0 ? .77f : 1.04f;
                    return Min(cap-2.8f*cleft,1.29f-.76f*Abs(u)-.41f*cross);
                case Relief.Bench:
                    float run=Floor((u+.13f*v+seam)*3.7f)*.17f;
                    return Min(1.03f,.78f+run-.27f*cross);
                case Relief.Fin:
                    return 1.09f-.94f*Abs(v-.24f*u+seam)-.51f*Abs(u-.28f);
                default:
                    float notch=Max(0,.31f-Abs(v-.44f*u+.19f));
                    return Min(.99f+.08f*u,1.37f-.72f*Abs(u)-.33f*cross-notch);
            }
        }

        void Mesa(RockBeds beds, float x0, float z0, int rx, int rz, float height, Relief? relief=null)
        {
            float ground = Sand.Bed(x0,z0);
            int cx=FloorToInt(x0*2), cz=FloorToInt(z0*2);
            float bias=Noise(cx,cz);
            var shape=relief ?? (Relief)(((cx>>1)^(cz>>1))&3);
            // Most joints run down the long axis of a mesa. Shift the beds
            // laterally as the wind strips soft layers from exposed ribs.
            float sign=bias<0 ? -1 : 1;
            float tilt=(shape==Relief.Fork ? .21f : .53f)*Noise(cz,cx);
            for (int j = -2*rz; j < 2*rz; j++)
            for (int i = -2*rx; i < 2*rx; i++)
            {
                int x = cx+i, z = cz+j;
                float sx=(x+.5f)*Cell, sz=(z+.5f)*Cell;
                if (Basin.GorgeLane(sx,sz)) continue;
                float u = i*Cell/rx, v = j*Cell/rz;
                float a = rz>rx ? v : u, b = rz>rx ? u : v;
                float joint=Noise(x>>3,z>>3);
                float flute=Abs(Sin(11*a+5*b+3*bias))+Abs(Sin(7*b-4*a+bias));
                float edge = Max(Abs(u),Abs(v)) + .32f*Min(Abs(u),Abs(v)) +
                    .09f*Sin(i*.39f+j*.12f) + .17f*Noise(i>>2,j>>2) + .04f*Noise(i,j);
                if (edge > 1.14f) continue;
                float top=Skyline(shape,(a+tilt*b)*sign,b-tilt*a,joint);
                float crown = height*Clamp(top+.11f*joint+.09f*(flute-1.3f),.13f,1.11f)+Noise(x>>1,z>>1);
                // Beds lie level, but the sand can drop several storeys over the
                // footprint. Join the toe to the actual sloping cap at this cell.
                // Keep the upper shelves eroded and the cut through the vault open.
                int foot = FloorToInt(dunes.Cap(sx,sz,out _)/Cell)-1;
                for (int k = -3; k < 12; k++)
                {
                    float limit=1-.026f*k+.22f*Noise(k,(int)x0);
                    if (k>1)
                    {
                        // A resistant seam protrudes only on its exposed face.
                        float seam=Noise((x+3*k)>>3,z>>3)+.38f*(flute-1.3f);
                        limit-=Max(0,.13f-.22f*seam+.075f*Sin(k*1.7f+3*b));
                    }
                    if (edge > limit) continue;
                    int lo = FloorToInt(2*(ground + k*height/10));
                    int hi = FloorToInt(2*(ground + Min(crown,(k+1)*height/10)));
                    // The two gorge bridges cross the strata at different levels.
                    if (Abs(sz+380)<8 && Abs(sx-Basin.Gorge(-380))<181) hi=Min(hi,86);
                    if (Abs(sz+277)<5 && Abs(sx-Basin.Gorge(-277))<101) hi=Min(hi,-8);
                    if (LastCrossing.InLane(sx,sz)) hi=Min(hi,74);
                    if (z >= 122 && z < 138 && x >= -60 && x < 62) hi = Min(hi,59);
                    if (z >= 138 && z < 175 && x >= 46 && x < 62) hi = Min(hi,FloorToInt(59-.25f*(z-138)));
                    if (k <= 1 && hi > lo) lo = Min(lo,foot);
                    beds.Add(x,z,lo,hi);
                }
            }
        }

    }
}

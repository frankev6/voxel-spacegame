using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // A single mesh shared by the breaching adult and calf. Nose is -X.
    // Keep the moving detail in local coordinates as on the Diver and Keel.
    internal sealed class Saltback
    {
        const float Cell=.375f;
        readonly List<Vector3> vertices=new(72000);
        readonly List<int> indices=new(108000);
        readonly List<Color32> colors=new(72000);
        readonly Color32 light=new(80,255,255,1), warm=new(255,159,80,1),
            bone=new(248,220,159,0), iron=new(33,48,58,0), brass=new(195,122,65,0);

        internal static Mesh Build()
        {
            var animal=new Saltback();
            animal.Body();
            animal.Spines();
            animal.Fins(-1);
            animal.Fins(1);
            var mesh=new Mesh { name="Saltback",indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(animal.vertices);
            // Bake a travelling stroke along the spine and a slower downward
            // sweep on the long fins. Coincident vertices share the same bend.
            var stroke=new Vector4[animal.vertices.Count];
            for (int i=0;i<stroke.Length;i++)
            {
                Vector3 v=animal.vertices[i];
                float tail=SmoothStep(0,1,InverseLerp(1,34,v.x));
                float fin=SmoothStep(0,1,InverseLerp(8,18,Abs(v.z)));
                stroke[i]=new Vector4(4.4f*tail,3.2f*fin,1.85f*tail,-22);
            }
            mesh.SetUVs(0,stroke);
            mesh.SetColors(animal.colors);
            mesh.SetTriangles(animal.indices,0);
            mesh.RecalculateNormals();
            var bounds=mesh.bounds;
            bounds.Expand(new Vector3(0,10,4));
            mesh.bounds=bounds;
            return mesh;
        }

        void Face(Vector3 p,Vector3 u,Vector3 v,Color32 color)
        {
            int n=vertices.Count;
            vertices.Add(p); vertices.Add(p+u); vertices.Add(p+u+v); vertices.Add(p+v);
            for (int i=0;i<4;i++) colors.Add(color);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n); indices.Add(n+2); indices.Add(n+3);
        }

        void Block(float x,float y,float z,float w,float h,float d,Color32 paint)
        {
            var a=new Vector3(x-w*.5f,y-h*.5f,z-d*.5f);
            var u=w*Vector3.right;
            var v=h*Vector3.up;
            var s=d*Vector3.forward;
            Face(a,s,v,paint); Face(a+u,v,s,paint);
            Face(a,u,s,paint); Face(a+v,s,u,paint);
            Face(a,v,u,paint); Face(a+s,u,v,paint);
        }

        static void Profile(float x,out float y,out float width,out float height)
        {
            float t=Clamp01((x+30)/60);
            y=2.3f*Sin(t*PI*1.5f)-3*Pow(t,6);
            width=9.4f*Pow(1-t,1.33f)+1.35f;
            height=7.5f*Pow(1-t,1.2f)+1.14f;
            if (t<.15f) width*=Sqrt(1-Pow((t-.15f)/.15f,2));
            if (t<.21f) height*=Sqrt(1-Pow((t-.21f)/.21f,2));
        }

        // Each vertical section is convex, including the upturned flukes. Store
        // two boundaries per column and emit just the exposed runs of sidewall.
        void Body()
        {
            const int nx=188,nz=62;
            var columns=new Vector2Int[nx,nz];
            for (int i=1;i<nx-1;i++)
            {
                float x=(i-80.5f)*Cell;
                Profile(x,out float y,out float width,out float height);
                for (int k=1;k<nz-1;k++)
                {
                    float z=Abs(k-30.5f)*Cell;
                    float lo=100,hi=-100;
                    if (x<30 && z<width)
                    {
                        float r=height*Pow(1-Pow(z/width,2.5f),.4f);
                        lo=y-r; hi=y+r;
                    }
                    if (Abs(x-28-.85f*z)<4*(1-z/10.4f))
                    {
                        lo=Min(lo,y+.15f*z-.91f);
                        hi=Max(hi,y+.15f*z+.91f);
                    }
                    if (lo<hi) columns[i,k]=new Vector2Int(FloorToInt(lo/Cell),CeilToInt(hi/Cell));
                }
            }
            Vector3 u=Cell*Vector3.right, v=Cell*Vector3.up, s=Cell*Vector3.forward;
            Color32 back=new(49,84,111,0), belly=new(82,130,144,0), flank=new(36,72,97,0);
            for (int i=1;i<nx-1;i++)
            for (int k=1;k<nz-1;k++)
            {
                var span=columns[i,k];
                if (span.x>=span.y) continue;
                Vector3 p=u*(i-81)+s*(k-31);
                Face(p+v*span.x,u,s,belly);
                Face(p+v*span.y,s,u,back);
                Side(p+u,s,columns[i+1,k]);
                Side(p+s,-s,columns[i-1,k]);
                Side(p,u,columns[i,k-1]);
                Side(p+s+u,-u,columns[i,k+1]);

                void Side(Vector3 edge,Vector3 across,Vector2Int next)
                {
                    int lower=Min(next.x,span.y), upper=Max(next.y,span.x);
                    if (lower>span.x) Face(edge+v*span.x,v*(lower-span.x),across,flank);
                    if (upper<span.y) Face(edge+v*upper,v*(span.y-upper),across,flank);
                }
            }
        }

        void Spines()
        {
            for (int k=0;k<12;k++)
            {
                float x=-19+3.75f*k;
                Profile(x,out float y,out _,out float h);
                for (int i=0;i<5;i++)
                    Block(x+i*.48f,y+h+.32f*i,0,.65f,1.1f+i*.15f,2.7f-.41f*i,
                        i<4?new Color32(53,96,118,0):brass);

                // A broken ladder of lights echoes the rhythm on the wind posts.
                for (int side=-1;side<=1;side+=2)
                {
                    for (int i=0;i<10;i++)
                    {
                        float t=(i*.1f-.44f)*1.42f;
                        float a=x+1.81f*(i*.1f-.25f);
                        Profile(a,out float b,out float width,out float height);
                        float z=width*Pow(1-Pow(Abs(t),2.5f),.4f);
                        bool lit=(i==3 || i==4 || i==6) && k%3!=2;
                        Block(a,b+height*t,side*(z+.23f),.38f,.26f+height*.11f,.64f,
                            lit?light:new Color32(81,133,151,0));
                    }
                    for (int j=0;j<4;j++)
                    {
                        float a=x+1.35f*Sin(k*5+j*2);
                        Profile(a,out float b,out float width,out float height);
                        Block(a,b-(.11f+.08f*j)*height,side*(width+.16f),.22f,.23f,.64f,light);
                    }
                }
            }
        }

        void Fins(int side)
        {
            // Long steering blades with a pale leading edge.
            for (int i=0;i<40;i++)
            {
                float t=i/40f;
                float x=-11+16*t+6*t*t, y=1-17*t+8*t*t, z=side*(5+t*13);
                float w=11.5f*Pow(1-t,.84f);
                Block(x,y,z,w,2.21f-1.8f*t,.8f,i%6==0?new Color32(72,141,146,0):new Color32(46,99,116,0));
                Block(x-w*.5f,y,z,.4f,.86f,.81f,bone);
                Block(x-w*.5f-.16f,y,z,.22f,.39f,.8f,i%5<2?light:brass);
            }
            for (int i=0;i<29;i++)
            {
                float t=i/29f;
                float x=-24+11*t, y=5.1f+8.2f*t-2*t*t, z=side*(4.9f+3*t);
                Block(x,y,z,2.5f-1.82f*t,1.7f-t,1.62f-t,i>16?bone:new Color32(87,122,125,0));
                if (i%5<=1) Block(x,y,z+side*(.68f-.38f*t),.71f,.69f,.43f,light);
            }
            for (int i=0;i<3;i++)
            {
                float x=-21+i*1.56f, z=side*(8.96f-.18f*i), y=2.95f+.4f*i;
                float r=1.03f-.213f*i;
                Block(x,y,z-side*.8f,r*2,r*2,1.8f,iron);
                Block(x,y,z+side*.18f,r*1.36f,r*1.36f,.4f,light);
            }
            // The glowing baleen hangs in six articulated strands.
            for (int i=0;i<6;i++)
            for (int j=0;j<=36;j++)
            {
                float t=j/36f;
                float x=-28+.85f*i+13*t*t, z=side*(4+.65f*i+3*t);
                float y=-.6f-7*t-3*Sin(3*t)+.45f*i;
                Block(x,y,z,.33f+.54f*t,.58f-.23f*t,.34f,j%6<2?warm:brass);
            }
        }
    }
}

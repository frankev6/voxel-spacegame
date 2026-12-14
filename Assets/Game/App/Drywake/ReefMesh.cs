using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // Flat plates and smooth, joined rings for soft tissue. Batches share the regular enamel material and ink pass.
    internal sealed class ReefMesh
    {
        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> triangles=new List<int>();
        readonly List<Vector4> motion=new List<Vector4>();
        internal Vector4 Sway;
        internal static Color32 Ink(int hex,int kind=7) =>
            new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)kind);
        internal void Box(Vector3 p,float w,float h,float d,Color32 c) =>
            Block(p,Vector3.right*(w*.5f),Vector3.up*(h*.5f),Vector3.forward*(d*.5f),c);

        internal void Beam(Vector3 p,Vector3 q,float w,float h,Color32 c)
        {
            var dir=(q-p).normalized;
            var u=Vector3.Cross(Abs(dir.y)>.95f?Vector3.forward:Vector3.up,dir).normalized;
            Block((p+q)*.5f,u*(w*.5f),Vector3.Cross(dir,u)*(h*.5f),(q-p)*.54f,c);
        }
        void Block(Vector3 p,Vector3 x,Vector3 y,Vector3 z,Color32 c)
        {
            Face(p+x,y,z,c); Face(p-x,z,y,c);
            Face(p+y,z,x,c); Face(p-y,x,z,c);
            Face(p+z,x,y,c); Face(p-z,y,x,c);
        }
        void Face(Vector3 p,Vector3 u,Vector3 v,Color32 c) =>
            Quad(p-u-v,p+u-v,p+u+v,p-u+v,c);

        void Vertex(Vector3 p,Color32 color)
        {
            positions.Add(p); colors.Add(color); motion.Add(Sway);
        }

        void Patch(int a,int b,int c,int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }

        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
        {
            int i=positions.Count;
            Vertex(a,color); Vertex(b,color); Vertex(c,color); Vertex(d,color);
            Patch(i,i+1,i+2,i+3);
        }

        // Reuse adjacent vertices across the seam so light travels around a fold.
        void Ring(Vector3 p,Vector3 u,Vector3 v,Color32 color,int sides,bool join)
        {
            int first=positions.Count;
            for(int i=0;i<sides;i++)
            {
                float a=i*(2*PI/sides);
                Vertex(p+u*Cos(a)+v*Sin(a),color);
                if(!join) continue;
                int j=first+i, k=first+(i+1)%sides;
                Patch(j-sides,k-sides,k,j);
            }
        }

        internal void Egg(Vector3 p,Vector3 radii,Color32 c,int n=12)
        {
            int count=Max(3,n/2);
            for(int i=0;i<=count;i++)
            {
                float a=PI*(i/(float)count-.5f);
                Ring(p+Vector3.forward*(radii.z*Sin(a)),Vector3.right*(radii.x*Cos(a)),
                    Vector3.up*(radii.y*Cos(a)),c,n,i>0);
            }
        }

        internal void Tube(Vector3 a,Vector3 control,Vector3 b,float r0,float r1,Color32 c,int steps=9,int sides=8)
        {
            var u=Vector3.right;
            int first=positions.Count;
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                var l=Vector3.Lerp(a,control,t);
                var h=Vector3.Lerp(control,b,t);
                var axis=(h-l).normalized;
                if(axis==Vector3.zero) axis=(b-a).normalized;
                var v=Vector3.Cross(axis,u);
                if(v.sqrMagnitude<.0001f) v=Vector3.Cross(axis,Abs(axis.y)<.9f?Vector3.up:Vector3.forward);
                v.Normalize();
                u=Vector3.Cross(v,axis);
                float r=Lerp(r0,r1,t);
                Ring(Vector3.Lerp(l,h,t),u*r,v*r,c,sides,i>0);
            }
            int end=positions.Count-sides;
            for(int i=1;i<sides-1;i++)
            {
                triangles.Add(first); triangles.Add(first+i+1); triangles.Add(first+i);
                triangles.Add(end); triangles.Add(end+i); triangles.Add(end+i+1);
            }
        }

        internal Mesh Bake(string name)
        {
            var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            m.SetVertices(positions); m.SetColors(colors); m.SetUVs(0,motion);
            m.SetTriangles(triangles,0);
            m.RecalculateNormals();
            var b=m.bounds;
            b.Expand(2);
            m.bounds=b;
            return m;
        }

        internal static Mesh Tank()
        {
            var m=new ReefMesh();
            var plate=Ink(0xe87029,2);
            var iron=Ink(0x374253);
            var ivory=Ink(0xffe5ad);
            m.Box(Vector3.zero,.43f,.41f,1.48f,iron);
            m.Box(Vector3.zero,.48f,.29f,1.36f,plate);
            m.Box(Vector3.zero,.32f,.46f,1.36f,plate);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=-1;i<=1;i++)
                {
                    m.Box(new Vector3(.142f*s,.167f,.434f*i),.12f,.094f,.40f,plate);
                    m.Box(new Vector3(.242f*s,0,.437f*i),.016f,.156f,.295f,iron);
                    for(int j=-2;j<=2;j++)
                        m.Box(new Vector3(.25f*s,0,.437f*i+j*.05f),.012f,.105f,.017f,Ink(0x8fbacc));
                }
                m.Box(new Vector3(0,0,.701f*s),.46f,.44f,.042f,ivory);
                m.Box(new Vector3(0,0,.733f*s),.27f,.319f,.034f,iron);
                m.Box(new Vector3(0,.04f,.754f*s),.212f,.117f,.017f,Ink(0x72f8fe,1));
                for(int i=-1;i<=1;i+=2)
                {
                    m.Box(new Vector3(0,0,i*.217f),.49f,.477f,.046f,iron);
                    m.Box(new Vector3(s*.17f,.24f,.217f*i),.071f,.02f,.08f,ivory);
                }
            }
            return m.Bake(GarageDesigns.Trim.ToString());
        }
        internal static Mesh Screw()
        {
            var m=new ReefMesh();
            m.Box(new Vector3(0,0,.13f),.49f,.49f,.22f,Ink(0x425266));
            m.Box(new Vector3(0,0,-.01f),.38f,.38f,.15f,Ink(0x20202d));
            for(int i=0;i<24;i++)
            {
                float a=PI*i/12;
                var r=new Vector3(Cos(a),Sin(a),0);
                var u=new Vector3(-r.y,r.x,0);
                m.Block(.218f*r-Vector3.forward*.112f,u*.03f,-r*.026f,Vector3.forward*.127f,Ink(0xd9451c,2));
                if(i%3==0) m.Beam(-Vector3.forward*.18f,.19f*r+.055f*u-Vector3.forward*.12f,.045f,.04f,Ink(0xf4b05d));
                if(i%2==0) m.Box(.211f*r-Vector3.forward*.24f,.025f,.025f,.02f,Ink(0x89fafb,1));
            }
            m.Box(Vector3.back*.18f,.11f,.11f,.107f,Ink(0xa1c9da));
            return m.Bake(GarageDesigns.Screw.ToString());
        }
    }
}

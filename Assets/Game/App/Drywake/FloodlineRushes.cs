using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>Rooted rushes at the wet margins. Their deterministic half-metre
    /// cells remember a wheel's direction even if the driver leaves the wetland.</summary>
    internal sealed class FloodlineRushes : System.IDisposable
    {
        const int Span=16;
        internal const float FullRange=96, FadeEnd=168;
        // Tile centres lie at most 11.32 m from a root. Four metres of movement
        // between checks still leaves every arriving patch fully collapsed.
        const float Load=FadeEnd+16, Release=Load+Span;
        readonly Transform parent;
        readonly Material surface;
        readonly Dictionary<int2,Patch> patches=new();
        readonly List<int2> retired=new();
        readonly Stack<Patch> pool=new();
        readonly Dictionary<int2,Vector3> bent = new Dictionary<int2,Vector3>();
        readonly List<Vector3> position = new List<Vector3>();
        readonly List<Vector3> normal = new List<Vector3>();
        readonly List<Vector4> flex = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> faces = new List<int>();
        Vector2 around=Vector2.positiveInfinity;
        uint previous;
        sealed class Patch
        {
            internal readonly Mesh Mesh=new Mesh {name="Saltgrass"};
            internal readonly List<Plant> Plants=new();
            internal bool Dirty;
        }
        struct Plant
        {
            public int2 Key;
            public Vector3 Root;
            public float Seed, Height;
        }

        internal FloodlineRushes(Transform root,Material surface)
        {
            parent=root;
            this.surface=surface;
        }

        Patch Acquire()
        {
            if (pool.Count>0) return pool.Pop();
            var patch=new Patch();
            var reeds=new GameObject("Floodline rushes");
            reeds.transform.SetParent(parent,false);
            reeds.AddComponent<MeshFilter>().sharedMesh=patch.Mesh;
            reeds.AddComponent<MeshRenderer>().sharedMaterial=surface;
            patch.Mesh.MarkDynamic();
            return patch;
        }

        internal static int2 Cell(Vector3 p) => new int2(FloorToInt(p.x*2),FloorToInt(p.z*2));

        internal bool Bend(Vector3 p,Vector3 velocity,float width,float dt)
        {
            velocity.y=0;
            if (velocity.sqrMagnitude<.51f || Sand.Rushes(p.x,p.z)<.04f) return false;
            var side=Vector3.Cross(Vector3.up,velocity.normalized);
            int count=CeilToInt(velocity.magnitude*dt*3);
            bool pressed=false;
            for (int j=0;j<=count;j++)
            for (int i=-1;i<=1;i++)
            {
                var key=Cell(p-velocity*(dt*j/Max(1,count))+side*(i*width*.43f));
                var tile=new int2(FloorToInt(key.x/(2f*Span)),FloorToInt(key.y/(2f*Span)));
                if (!patches.TryGetValue(tile,out var patch) || patch==null || bent.ContainsKey(key)) continue;
                bent.Add(key,velocity.normalized);
                patch.Dirty=true;
                pressed=true;
            }
            return pressed;
        }

        static float DistanceSquared(Vector2 point,int2 key)
        {
            float dx=(key.x+.5f)*Span-point.x, dz=(key.y+.5f)*Span-point.y;
            return dx*dx+dz*dz;
        }

        internal void Update(Badlands world,Vector3 centre)
        {
            // Only the roots whose support changed need a new mesh. A distant
            // collapse can reach a bank well outside the original excavation.
            if (previous!=world.Revision)
            {
                previous=world.Revision;
                foreach (var patch in patches.Values)
                    if (patch!=null) Ground(patch,world);
            }

            var focus=new Vector2(centre.x,centre.z);
            if ((focus-around).sqrMagnitude<16) return;
            around=focus;
            retired.Clear();
            foreach (var entry in patches)
            {
                if (DistanceSquared(focus,entry.Key)<=Release*Release) continue;
                retired.Add(entry.Key);
                var patch=entry.Value;
                if (patch==null) continue;
                patch.Mesh.Clear();
                patch.Plants.Clear();
                patch.Dirty=false;
                pool.Push(patch);
            }
            foreach (var key in retired) patches.Remove(key);

            for (int z=FloorToInt((centre.z-Load)/Span);z<=FloorToInt((centre.z+Load)/Span);z++)
            for (int x=FloorToInt((centre.x-Load)/Span);x<=FloorToInt((centre.x+Load)/Span);x++)
            {
                var key=new int2(x,z);
                if (DistanceSquared(focus,key)>Load*Load || patches.ContainsKey(key)) continue;
                // Store a null marker for dry tiles. They never allocate a renderer.
                var patch=Seed(x*Span,z*Span);
                patches.Add(key,patch);
                if (patch!=null) Ground(patch,world);
            }
        }

        Patch Seed(int x0,int z0)
        {
            Patch patch=null;
            for (int z=z0;z<z0+Span;z++)
            for (int x=x0;x<x0+Span;x++)
            {
                if (Sand.Rushes(x,z)<.05f) continue;
                for (int j=0;j<4;j++)
                {
                    uint bits=math.hash(new int3(x,z,j));
                    bits=unchecked((bits^(bits>>14))*0x7feb352du);
                    bits^=bits>>16;
                    float u=x+.5f*(j&1)+(bits&255)*(.5f/256);
                    float v=z+.5f*(j>>1)+((bits>>8)&255)*(.5f/256);
                    float strength=Sand.Rushes(u,v);
                    if (strength<.14f+((bits>>16)&255)*(.82f/255)) continue;
                    patch??=Acquire();
                    float seed=(bits>>24)/255f;
                    var root=new Vector3(u,float.NegativeInfinity,v);
                    patch.Plants.Add(new Plant { Root=root,Key=Cell(root),Seed=seed,
                        Height=(.73f+seed*.78f)*strength });
                }
            }
            return patch;
        }

        static void Ground(Patch patch,Badlands world)
        {
            for (int j=0;j<patch.Plants.Count;j++)
            {
                var plant=patch.Plants[j];
                var probe=new Vector3(plant.Root.x,2,plant.Root.z);
                float height=float.NegativeInfinity;
                if (world.Sample(probe,3,out var hit) &&
                    hit.Surface!=GroundSurface.Metal && hit.Surface!=GroundSurface.Rock &&
                    !world.Solid(hit.Point+Vector3.up*.22f)) height=hit.Point.y;
                if (plant.Root.y==height) continue;
                plant.Root.y=height;
                patch.Plants[j]=plant;
                patch.Dirty=true;
            }
        }

        // Double-sided strips keep their real contact shadows when laid flat.
        void Blade(Vector3 anchor,Vector3 root,Vector3 middle,Vector3 tip,Vector3 side,Color32 leaf,Color32 flower)
        {
            int i=position.Count;
            position.Add(root-side*.42f); position.Add(root+side*.42f);
            position.Add(middle-side); position.Add(middle+side); position.Add(tip);
            float bend=Max(0,tip.y-root.y);
            var uv=new Vector4(0,anchor.y,anchor.x,anchor.z);
            flex.Add(uv); flex.Add(uv);
            uv.x=.28f*bend;
            flex.Add(uv); flex.Add(uv);
            uv.x=bend;
            flex.Add(uv);
            Vector3 n=Vector3.Cross(side,tip-root).normalized;
            n.y=Abs(n.y)+.46f;
            for (int j=0;j<5;j++) normal.Add(n);
            var baseColor=new Color32(68,63,42,9);
            colors.Add(baseColor); colors.Add(baseColor); colors.Add(leaf); colors.Add(leaf); colors.Add(flower);
            Triangle(i,i+1,i+2); Triangle(i+1,i+3,i+2); Triangle(i+2,i+3,i+4);
        }

        void Triangle(int a,int b,int c)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
            faces.Add(c); faces.Add(b); faces.Add(a);
        }

        internal void Flush()
        {
            foreach (var patch in patches.Values)
                if (patch!=null && patch.Dirty) Upload(patch);
        }

        void Upload(Patch patch)
        {
            patch.Dirty=false;
            var mesh=patch.Mesh;
            mesh.Clear();
            position.Clear(); normal.Clear(); colors.Clear(); flex.Clear(); faces.Clear();
            foreach (var plant in patch.Plants)
            {
                var p=plant.Root;
                if (float.IsNegativeInfinity(p.y)) continue;
                float r=plant.Seed;
                bool flat=bent.TryGetValue(plant.Key,out var trail);
                Vector3 up=flat ? Vector3.up*.09f+trail*.81f : Vector3.up;
                float h=plant.Height;
                float azimuth=r*6.28f;
                var axis=new Vector3(Sin(azimuth),0,Cos(azimuth));
                Color32 straw=new Color32(225,180,81,9), gold=new Color32(254,224,149,9);
                Color32 leaf = r<.38f ? new Color32(154,154,69,9) : new Color32(65,124,101,9);
                for (int j=0;j<3;j++)
                {
                    var side=new Vector3(axis.z,0,-axis.x);
                    float height=h*(.69f+.16f*j);
                    var foot=p+axis*.06f-Vector3.up*.027f;
                    var head=foot+(up+axis*(.49f-.19f*j))*height;
                    Blade(p,foot,foot+(up*.54f+axis*.08f)*height,head,side*(.034f+.017f*r),
                        j==2 && r>.7f ? straw : leaf,j==2 ? gold : straw);
                    axis=side*.866f-axis*.5f;
                }
            }
            if (position.Count==0) return;
            mesh.SetVertices(position);
            mesh.SetNormals(normal);
            mesh.SetUVs(0,flex);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces,0);
            // The vertex shader swings the tallest tips by up to 0.7 metres.
            var bounds=mesh.bounds;
            bounds.Expand(new Vector3(1.6f,0,1.6f));
            mesh.bounds=bounds;
        }

        public void Dispose()
        {
            foreach (var patch in patches.Values) if (patch!=null) Object.Destroy(patch.Mesh);
            foreach (var patch in pool) Object.Destroy(patch.Mesh);
        }
    }
}

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>Rooted rushes at the wet margins. Their deterministic half-metre
    /// cells remember a wheel's direction even if the driver leaves the wetland.</summary>
    internal sealed class FloodlineRushes : System.IDisposable
    {
        readonly Mesh mesh = new Mesh {name="Saltgrass",indexFormat=IndexFormat.UInt32};
        readonly Dictionary<int2,Vector3> bent = new Dictionary<int2,Vector3>();
        readonly List<Plant> plants = new List<Plant>();
        readonly List<Vector3> position = new List<Vector3>();
        readonly List<Vector3> normal = new List<Vector3>();
        readonly List<Vector2> flex = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> faces = new List<int>();
        Vector3 around = Vector3.up*10000;
        uint previous;
        bool dirty;
        struct Plant
        {
            public int2 Key;
            public Vector3 Root;
            public float Seed, Height;
        }

        internal FloodlineRushes(Transform root,Material surface)
        {
            var reeds=new GameObject("Floodline rushes");
            reeds.transform.SetParent(root,false);
            reeds.AddComponent<MeshFilter>().sharedMesh=mesh;
            reeds.AddComponent<MeshRenderer>().sharedMaterial=surface;
            mesh.MarkDynamic();
        }

        internal static int2 Cell(Vector3 p) => new int2(FloorToInt(p.x*2),FloorToInt(p.z*2));

        internal bool Bend(Vector3 p,Vector3 velocity,float width,float dt)
        {
            velocity.y=0;
            if (plants.Count==0 || velocity.sqrMagnitude<.51f || Sand.Rushes(p.x,p.z)<.04f) return false;
            var side=Vector3.Cross(Vector3.up,velocity.normalized);
            int count=CeilToInt(velocity.magnitude*dt*3);
            bool pressed=false;
            for (int j=0;j<=count;j++)
            for (int i=-1;i<=1;i++)
            {
                var key=Cell(p-velocity*(dt*j/Max(1,count))+side*(i*width*.43f));
                if (bent.ContainsKey(key)) continue;
                bent.Add(key,velocity.normalized);
                pressed=true;
            }
            dirty|=pressed;
            return pressed;
        }

        internal void Update(Badlands world,Vector3 centre)
        {
            if ((centre-around).sqrMagnitude>100 || previous!=world.Revision)
            {
                previous=world.Revision;
                around=centre;
                dirty=plants.Count>0;
                plants.Clear();
                int x0=FloorToInt(centre.x), z0=FloorToInt(centre.z);
                for (int z=z0-55;z<=z0+55;z++)
                for (int x=x0-55;x<=x0+55;x++)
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
                        if (!world.Sample(new Vector3(u,2,v),3,out var hit) ||
                            hit.Surface==GroundSurface.Metal || hit.Surface==GroundSurface.Rock ||
                            world.Solid(hit.Point+Vector3.up*.22f)) continue;
                        float seed=(bits>>24)/255f;
                        plants.Add(new Plant { Root=hit.Point,Key=Cell(hit.Point),Seed=seed,
                            Height=(.73f+seed*.78f)*strength });
                        dirty=true;
                    }
                }
            }
        }

        // Double-sided strips keep their real contact shadows when laid flat.
        void Blade(Vector3 root,Vector3 middle,Vector3 tip,Vector3 side,Color32 leaf,Color32 flower)
        {
            int i=position.Count;
            position.Add(root-side*.42f); position.Add(root+side*.42f);
            position.Add(middle-side); position.Add(middle+side); position.Add(tip);
            float bend=Max(0,tip.y-root.y);
            flex.Add(default); flex.Add(default);
            flex.Add(new Vector2(.28f*bend,0)); flex.Add(new Vector2(.28f*bend,0));
            flex.Add(new Vector2(bend,0));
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
            if (!dirty) return;
            dirty=false;
            mesh.Clear();
            if (plants.Count==0) return;
            position.Clear(); normal.Clear(); colors.Clear(); flex.Clear(); faces.Clear();
            foreach (var plant in plants)
            {
                var p=plant.Root;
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
                    Blade(foot,foot+(up*.54f+axis*.08f)*height,head,side*(.034f+.017f*r),
                        j==2 && r>.7f ? straw : leaf,j==2 ? gold : straw);
                    axis=side*.866f-axis*.5f;
                }
            }
            mesh.SetVertices(position);
            mesh.SetNormals(normal);
            mesh.SetUVs(0,flex);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces,0);
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}

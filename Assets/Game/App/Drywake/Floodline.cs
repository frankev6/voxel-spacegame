using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§3.2,5.4. A translucent, non-supporting water sheet intersects
    /// the live sediment. Travel displaces a widening pair of crests in world space.</summary>
    internal sealed class Floodline : System.IDisposable
    {
        readonly GameObject root = new GameObject("Floodline");
        readonly Material water, foam;
        readonly Mesh sheet, wake;
        readonly FloodlineRushes grass;
        const int Capacity = 640;
        readonly Crest[] crests = new Crest[Capacity];
        readonly Trail[] bows = new Trail[GarageDesigns.Count];
        readonly Vector3[] points = new Vector3[4*Capacity];
        readonly Color32[] tones = new Color32[4*Capacity];
        readonly Vector2[] tex = new Vector2[4*Capacity];
        readonly int[] faces = new int[6*Capacity];
        readonly ContactHistory<Trail> trails = new();
        int first, live;
        float seconds;
        struct Trail
        {
            public Vector3 Point, Side;
            public float Time, Width, Flow;
            public Fitting Part;
        }

        struct Crest
        {
            public Trail Start, End;
            public float Amplitude;
            public bool Ripple;
        }

        internal Floodline(Material dust,Material surface)
        {
            water = new Material(dust) { renderQueue = (int)RenderQueue.Transparent-90 };
            water.SetFloat("_Print",5);
            foam = new Material(dust) { renderQueue = (int)RenderQueue.Transparent-85 };
            foam.SetFloat("_Print",6);
            sheet = MeshFor("Shallows",water);
            Fill(sheet);
            wake = MeshFor("Displaced brine",foam);
            wake.MarkDynamic();
            for (int i=0;i<Capacity;i++)
            {
                int v=i*4, f=i*6;
                faces[f]=v; faces[f+1]=v+2; faces[f+2]=v+1;
                faces[f+3]=v+1; faces[f+4]=v+2; faces[f+5]=v+3;
            }
            if (surface) grass = new FloodlineRushes(root.transform,surface);
        }

        Mesh MeshFor(string name,Material coating)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(root.transform,false);
            var mesh = new Mesh {name=name};
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = piece.AddComponent<MeshRenderer>();
            view.sharedMaterial = coating;
            view.shadowCastingMode = ShadowCastingMode.Off;
            return mesh;
        }

        // Only emit quads touching a channel. Shoreline occlusion comes from the
        // actual bed, so the wet edge also runs around piers, tyres and cuts.
        static void Fill(Mesh mesh)
        {
            const int Span = 952;
            var rows = new int[Span*2];
            var mask = new float[Span*2];
            var vertices = new List<Vector3>();
            var weights = new List<Vector2>();
            var indices = new List<int>();
            for (int z=22;z<=2336;z+=2)
            {
                int row = ((z/2)&1)*Span, last = Span-row;
                for (int i=0;i<Span;i++)
                {
                    int k=row+i;
                    rows[k]=-1;
                    mask[k]=Max(Sand.Brine(i*2-926,z),Sounding.Surface(i*2-926,z));
                    if (i==0 || z==22) continue;
                    int j=last+i;
                    if (Max(Max(mask[j],mask[j-1]),Max(mask[k],mask[k-1]))<.16f) continue;
                    int a=Corner(j-1,z-2), b=Corner(j,z-2), c=Corner(k-1,z), d=Corner(k,z);
                    indices.Add(a); indices.Add(c); indices.Add(b);
                    indices.Add(b); indices.Add(c); indices.Add(d);
                }
            }
            mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,weights);
            mesh.SetTriangles(indices,0);

            int Corner(int k,int z)
            {
                if (rows[k]>=0) return rows[k];
                rows[k]=vertices.Count;
                vertices.Add(new Vector3((k%Span)*2-926,Sand.WaterLevel,z));
                weights.Add(new Vector2(mask[k],0));
                return rows[k];
            }
        }

        internal void Update(Badlands world,Vector3 centre,float now,Vector3 wind)
        {
            seconds=now;
            Shader.SetGlobalVector("_FloodWind",wind);
            Shader.SetGlobalVector("_RushFocus",new Vector4(centre.x,centre.z,
                FloodlineRushes.FullRange,1f/(FloodlineRushes.FadeEnd-FloodlineRushes.FullRange)));
            grass?.Update(world,centre);
        }

        internal bool Bend(Vector3 p,Vector3 velocity,float width,float dt) =>
            grass!=null && grass.Bend(p,velocity,width,dt);

        internal void Ripple(Vector3 p,float force)
        {
            p.y=Sand.WaterLevel+.022f;
            var trail=new Trail {Point=p,Time=seconds};
            Add(new Crest {Start=trail,End=trail,Amplitude=force,Ripple=true});
        }

        void Add(Crest crest)
        {
            if (live==Capacity) { first=(first+1)%Capacity; live--; }
            crests[(first+live++)%Capacity]=crest;
        }

        // Afloat vehicles leave two connected ribbons even when all wheels
        // have cleared the bed. Keep history in the same pool as ford spray.
        internal void Hull(MotorPool ride)
        {
            ref var last=ref bows[ride.Design];
            var body=ride.Body;
            var velocity=Vector3.ProjectOnPlane(body.Velocity,Vector3.up);
            float speed=velocity.magnitude;
            if(!ride.Motion.Water.Wet || body.Position.y< -1.94f || speed<.7f)
            {
                last=default;
                return;
            }
            var axis=velocity/speed;
            var p=body.Position+axis*1.23f;
            p.y=Sand.WaterLevel+.024f;
            var side=Vector3.Cross(Vector3.up,axis);
            float push=Clamp01((speed-.7f)/9)*InverseLerp(-1.94f,-1.4f,body.Position.y);
            var next=new Trail{Point=p,Time=seconds,Side=side,Width=1.12f,Flow=1.2f+4.5f*push};
            float gap=(last.Point-p).sqrMagnitude;
            if(last.Width>0 && seconds-last.Time<.35f && gap<24 && Vector3.Dot(side,last.Side)>.56f)
            {
                if(gap<.052f) return;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var a=last;
                    var b=next;
                    a.Side*=sign;
                    b.Side*=sign;
                    Add(new Crest{Start=a,End=b,Amplitude=push});
                }
            }
            last=next;
        }

        internal void Roll(int design,int patch,WheelContact c)
        {
            ref var last=ref trails.At(design,patch);
            if (!c.Grounded || c.Load<=0 || c.Surface!=GroundSurface.Brine)
            {
                last=default;
                return;
            }
            var p=c.Point;
            p.y=Sand.WaterLevel+.022f;
            float speed=c.Velocity.magnitude;
            float age=seconds-last.Time;
            float load=Clamp01(.35f+.55f*c.Load+.07f*c.Slip);
            bool near=last.Part==c.Part && age<=.48f;
            if (near && (p-last.Point).sqrMagnitude<.15f)
            {
                if (age<.38f) return;
                if (c.Hover) Ripple(p,load*.59f);
            }
            else if (near && (p-last.Point).sqrMagnitude<30)
            {
                Vector3 outward=Vector3.Cross(Vector3.up,p-last.Point).normalized;
                float rate=Clamp(speed*.21f+.12f*c.Slip,1.1f,4.2f);
                float size=c.Width*(c.Hover?.48f:.29f);
                var next=new Trail {Point=p,Side=outward,Time=seconds,Width=size,Flow=rate,Part=c.Part};
                if (Vector3.Dot(last.Side,outward)<.15f) last.Side=outward;
                for (int sign=-1;sign<=1;sign+=2)
                {
                    var a=last; a.Side*=sign;
                    var b=next; b.Side*=sign;
                    Add(new Crest {Start=a,End=b,Amplitude=load*Clamp01(.2f+speed*.079f)});
                }
                last=next;
                return;
            }
            else if (speed>1 || c.Hover) Ripple(p,load);
            last=new Trail {Point=p,Time=seconds,Part=c.Part,Width=c.Width*.32f,Flow=1.1f};
        }

        internal static float Spread(float velocity,float age) =>
            velocity*age/(1+.48f*age);

        static void Edge(Trail t,float now,int v,float amplitude,Vector3[] p,Color32[] colors,Vector2[] uv)
        {
            float age=now-t.Time;
            float height=Clamp01(amplitude*(1-age*.56f));
            var centre=t.Point+t.Side*(t.Width+Spread(t.Flow,age));
            float width=.18f+.23f*age+.19f*height;
            p[v]=centre-t.Side*width;
            p[v+1]=centre+t.Side*width;
            uv[v]=new Vector2(0,age);
            uv[v+1]=new Vector2(1,age);
            colors[v]=colors[v+1]=new Color32(0,0,0,(byte)(height*228));
        }

        internal void Flush()
        {
            grass?.Flush();
            if (live==0) return;
            while (live>0 && seconds-crests[first].End.Time>1.8f)
            {
                first=(first+1)%Capacity;
                live--;
            }
            wake.Clear();
            if (live==0) return;
            for (int i=0;i<live;i++)
            {
                var c=crests[(first+i)%Capacity];
                int v=i*4;
                if (!c.Ripple)
                {
                    Edge(c.Start,seconds,v,c.Amplitude,points,tones,tex);
                    Edge(c.End,seconds,v+2,c.Amplitude,points,tones,tex);
                    continue;
                }
                float age=seconds-c.Start.Time;
                float radius=.16f+Spread(2.37f,age);
                for (int j=0;j<4;j++)
                {
                    var uv=new Vector2(j&1,j>>1);
                    tex[v+j]=uv;
                    points[v+j]=c.Start.Point+new Vector3(2*uv.x-1,0,2*uv.y-1)*radius;
                    tones[v+j]=new Color32(255,0,0,(byte)(215*Clamp01(c.Amplitude*(1-age*.81f))));
                }
            }
            wake.SetVertices(points,0,live*4);
            wake.SetColors(tones,0,live*4);
            wake.SetUVs(0,tex,0,live*4);
            wake.SetTriangles(faces,0,live*6,0);
        }

        public void Dispose()
        {
            grass?.Dispose();
            Object.Destroy(root);
            Object.Destroy(water);
            Object.Destroy(foam);
            Object.Destroy(sheet);
            Object.Destroy(wake);
        }
    }
}

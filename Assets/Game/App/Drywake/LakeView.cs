using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    internal sealed partial class LakeView : System.IDisposable
    {
        readonly Transform root,lens;
        readonly Material surface;
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Transform[] shoals=new Transform[19], bells=new Transform[12];
        readonly Transform[] roots=new Transform[132];
        readonly Transform[] beds=new Transform[36], schools=new Transform[36];
        readonly Vector3[] habitats=new Vector3[19], flee=new Vector3[19];
        uint revision=uint.MaxValue;
        readonly Vector4[] lamps=new Vector4[2*Sounding.MarkerPairs];
        readonly List<Vector3> coordinates=new List<Vector3>(4096);
        readonly Mesh dust;
        readonly Material suspended;
        readonly List<Vector3> motes=new List<Vector3>(4096);
        readonly List<Color> colors=new List<Color>(4096);
        readonly List<int> faces=new List<int>(6144);

        static float Rand(int i)=>Badlands.Noise(i,315)+.5f;

        internal LakeView(Transform parent,Transform camera,Material metal,Material smoke,ModelLibrary models)
        {
            root=new GameObject("Sounding").transform;
            root.SetParent(parent,false);
            surface=metal;
            lens=camera;
            for(int i=0;i<4;i++)
            {
                var garden=Garden(i);
                for(int k=i;k<beds.Length;k+=4) beds[k]=Make(garden,Vector3.zero);
                for(int j=i;j<roots.Length;j+=4)
                {
                    // Vary species independently of the side of the channel.
                    float z=861+Rand(j+500)*206;
                    float x=110+(Rand(17*j+900)>.5f?1:-1)*(4+Rand(j*7)*Lerp(18,120,InverseLerp(864,1040,z)));
                    if(j>=102)
                    {
                        z=1095+Rand(j+17)*197;
                        x=Sounding.Channel(z)+(j%2==0?-1:1)*(8+Rand(j)*15);
                    }
                    else if(j<22)
                    {
                        z=874+Rand(j+200)*97;
                        x=110+(j%2==0?-1:1)*(4+Rand(j)*13);
                    }
                    Vector3 anchor=new Vector3(x,Sand.Bed(x,z)-.24f,z);
                    var piece=Make(garden,anchor);
                    piece.localScale=Vector3.one*(.73f+1.4f*Rand(j+110));
                    piece.localRotation=Quaternion.Euler(0,361*Rand(j+192),0);
                    roots[j]=piece;
                }
            }

            for(int i=0;i<3;i++)
            {
                var cloud=School(i);
                for(int k=i;k<schools.Length;k+=3) schools[k]=Make(cloud,Vector3.zero);
                for(int j=i;j<shoals.Length;j+=3)
                {
                    shoals[j]=Make(cloud,Vector3.zero);
                    float z=878+j*12;
                    habitats[j]=new Vector3(110+Sin(j*3.61f)*(j<3?7:22),-3-Min(50,(z-878)*.32f)*(.54f+.45f*Rand(j)),z);
                    if(j>13) habitats[j]=new Vector3(110+(j%2==0?-1:1)*(8+Rand(j)*9),-45-7*(j-14),1010+17*(j-14));
                }
            }
            var medusa=Jelly();
            for(int i=0;i<bells.Length;i++) bells[i]=Make(medusa,Vector3.zero);
            BuildProcession(models);
            BuildRays();
            dust=new Mesh{name="Plankton and eddies"};
            dust.MarkDynamic();
            suspended=new Material(smoke);
            suspended.SetFloat("_Print",8);
            Make(dust,Vector3.zero,suspended);
            root.gameObject.SetActive(false);
        }

        Transform Make(Mesh mesh,Vector3 p,Material coating=null)
        {
            if(!owned.Contains(mesh)) owned.Add(mesh);
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(root,false);
            obj.transform.position=p;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=coating?coating:surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return obj.transform;
        }

        static Mesh Garden(int species)
        {
            var m=new ReefMesh();
            for(int i=0;i<18;i++)
            {
                float a=i*2.3999f,r=.11f*i;
                Vector3 from=new Vector3(Sin(a)*r,-.26f,Cos(a)*r);
                float size=.65f+Rand(i*15)*1.32f;
                for(int j=0;j<7;j++)
                {
                    float f=j/6f;
                    var to=from+new Vector3(Sin(a+.23f*j)*.17f,.34f+Rand(j+i)*.13f,Cos(a)*.165f)*size;
                    m.Sway=new Vector4(.31f*f*f,a+f*2,1.05f,-31);
                    if(species==0 || species==2)
                    {
                        int tint=species==0?(j<3?0x12636a:0x5fc185):(j<4?0x8c3155:0xec5140);
                        m.Beam(from,to,.094f*size,.09f,Ink(tint));
                        float dir=(j%2==0?-1:1)*.34f;
                        var tip=to+new Vector3(dir,.24f,.06f)*size;
                        m.Beam(from,tip,.18f*size,.052f,Ink(tint));
                        if(j>4 && i%2==0) m.Box(tip,.071f,.104f,.071f,Ink(species==2?0xff9252:0x60ffee,1));
                    }
                    else
                    {
                        m.Beam(from,to,.16f,.13f,Ink(species==1?0x543263:0x085d6c));
                        if(j>=3)
                        {
                            float width=species==1?.42f:.23f;
                            m.Box(to,width*size,.08f,width*.78f*size,Ink(species==1?0xba5888:0x41a29c));
                            if(j==6) m.Box(to+Vector3.up*.06f,.175f,.076f,.15f,Ink(species==1?0xff8fb7:0x75ffe4,1));
                        }
                    }
                    from=to;
                }
            }
            return m.Bake("Filter garden");
        }

        static Mesh School(int kind)
        {
            var m=new ReefMesh();
            for(int i=0;i<34;i++)
            {
                float a=i*2.3999f;
                var p=new Vector3(Cos(a)*Rand(i*2)*3,Sin(a)*Rand(i*11)*1.77f,(Rand(i+300)-.5f)*9);
                float k=.58f+.75f*Rand(i+43);
                var stripe=Ink(kind==1?0xffbd40:kind==0?0x4aeecf:0xff5932,1);
                m.Sway=new Vector4(.26f,a,2.1f,-31);
                m.Box(p,.122f*k,.174f*k,.46f*k,Ink(kind==1?0xe47f22:0x419aa9));
                m.Box(p-Vector3.forward*.174f*k,.084f*k,.125f*k,.29f*k,Ink(0x68a9b2));
                m.Box(p+Vector3.forward*.24f*k,.086f*k,.09f*k,.09f*k,Ink(0x88c9cd));
                m.Beam(p,p+new Vector3(0,.19f,-.15f)*k,.031f,.073f,Ink(0x4382a4));
                m.Box(p+Vector3.up*.043f*k,.094f*k,.135f*k,.34f*k,Ink(0x213b56));
                m.Box(p+Vector3.forward*.143f*k,.135f*k,.053f*k,.071f*k,stripe);
                m.Sway.x=.41f;
                for(int s=-1;s<=1;s+=2)
                    m.Beam(p-Vector3.forward*.18f*k,p+new Vector3(0,s*.12f,-.36f)*k,.034f,.046f,Ink(kind==1?0xe89442:0x5bb9ce));
            }
            return m.Bake("Needleglass");
        }

        static Mesh Jelly()
        {
            var m=new ReefMesh();
            for(int i=0;i<14;i++)
            {
                float a=i*PI/7;
                var dir=new Vector3(Cos(a),0,Sin(a));
                var p=dir*.53f;
                m.Beam(p,p*.68f+Vector3.up*.34f,.23f,.1f,Ink(0x9786dc));
                m.Box(p,.22f,.046f,.18f,Ink(0x89eeff,1));
                for(int j=0;j<9;j++)
                {
                    m.Sway=new Vector4(.4f*j/9,a+j*.71f,1.8f,-31);
                    p=dir*(.49f-.033f*j)-Vector3.up*j*.255f;
                    m.Box(p,.039f,.28f,.041f,Ink(j%4==0?0xea96da:0x6d577f,j%4==0?1:7));
                }
                m.Sway=default;
            }
            m.Box(Vector3.up*.28f,.53f,.28f,.53f,Ink(0xff9fff,1));
            return m.Bake("Glass bell");
        }

        internal void Present(Valley valley)
        {
            var s=valley.Sim;
            Vector3 p=lens.position;
            float t=s.Tick/60f;
            float wet=Sounding.Inside(p)?InverseLerp(.01f,-.15f,p.y):0;
            float cave=InverseLerp(1053,1092,p.z)*InverseLerp(135,87,Abs(p.x-110))*InverseLerp(-33,-59,p.y)*InverseLerp(1455,1405,p.z);
            float alarm=SmoothStep(0,1,InverseLerp(.35f,4.3f,s.WakePhase));
            Shader.SetGlobalVector("_Sounding",new Vector4(wet,cave,alarm,Sounding.Surface(p.x,p.z)));
            Shader.SetGlobalVector("_LakeAim",lens.forward);
            bool show=p.z>690;
            if(root.gameObject.activeSelf!=show) root.gameObject.SetActive(show);
            if(!show) return;
            if(revision!=valley.Rocks.Revision)
            {
                revision=valley.Rocks.Revision;
                for(int i=0;i<lamps.Length;i++)
                {
                    var centre=Sounding.MarkerBase(i/2,i%2==0?-1:1,out _)+Vector3.up*.875f;
                    lamps[i]=new Vector4(centre.x,centre.y,centre.z,valley.Rocks.Solid(centre)?1:0);
                }
                Shader.SetGlobalVectorArray("_ReefLamps",lamps);
                foreach(var plant in roots) plant.gameObject.SetActive(valley.Rocks.Solid(plant.position));
            }
            for(int i=0;i<shoals.Length;i++)
            {
                float a=t*(.25f+.17f*Rand(i))+i*2.34f;
                Vector3 home=habitats[i];
                var here=home+new Vector3(Cos(a)*9,Sin(2*a),Sin(a)*3);
                var delta=here-s.Diver.Position;
                float near=InverseLerp(9,1,delta.magnitude);
                flee[i]=Vector3.MoveTowards(flee[i],delta.normalized*(near*5),Time.unscaledDeltaTime*5);
                here+=flee[i];
                here.y=Min(-1.78f,Max(here.y,Sand.Bed(here.x,here.z)+1.35f));
                // Keep the whole shoal below the meniscus in the nursery.
                float size=Clamp01((-here.y-.25f)*.37f);
                shoals[i].localScale=Vector3.one*size;
                var forward=new Vector3(-Sin(a)*9,2*Cos(2*a),Cos(a)*3)+flee[i];
                shoals[i].SetPositionAndRotation(here,Quaternion.LookRotation(forward));
            }
            for(int i=0;i<bells.Length;i++)
            {
                float a=t*.94f+i*5.19f;
                float z=i<7?902+i*22:1060+(i-7)*39;
                var pos=new Vector3(Sounding.Channel(z)+(i%2==1?1:-1)*(4+i%4)+2*Sin(a*.35f),Max(-79,-6-i*i*.98f)+1.21f*Sin(a),z);
                bells[i].position=pos;
                bells[i].localScale=new Vector3(1+.16f*Cos(a*2),1-.14f*Cos(a*2),1+.16f*Cos(a*2))*(1+i*.27f);
            }
            OuterWater(valley,p,t);
            Procession(s,t,alarm);
            Migrate(t);
            Particles(s,p,t,wet);
        }

        // Each slot visits one residue class of a fixed grid. Wrap only
        // beyond the extinction distance, leaving the dive route hand planted.
        void OuterWater(Valley valley,Vector3 eye,float t)
        {
            const int pitch=51;
            int left=FloorToInt(eye.x/pitch)-3, back=FloorToInt(eye.z/pitch)-3;
            for(int k=0;k<beds.Length;k++)
            {
                int i=left+(k%6-left%6+6)%6, j=back+(k/6-back%6+6)%6;
                int seed=i*97+j*391;
                float x=(i+.24f+.52f*Rand(seed))*pitch,z=(j+.24f+.52f*Rand(seed+1))*pitch;
                bool outer=(Abs(x-110)>151 || z>1480) && Sounding.Radius(x,z)<.97f;
                var bed=beds[k];
                var group=schools[k];
                float bottom=outer?Sand.Bed(x,z):0;
                if(bottom> -10 || (x-eye.x)*(x-eye.x)+(z-eye.z)*(z-eye.z)>111*111)
                {
                    if(bed.gameObject.activeSelf) bed.gameObject.SetActive(false);
                    if(group.gameObject.activeSelf) group.gameObject.SetActive(false);
                    continue;
                }
                var anchor=new Vector3(x,bottom-.36f,z);
                bed.position=anchor;
                bed.localScale=Vector3.one*(1.24f+Rand(seed+2)*2.1f);
                bool visible=(anchor-eye).sqrMagnitude<105*105 && valley.Rocks.Solid(anchor);
                if(bed.gameObject.activeSelf!=visible) bed.gameObject.SetActive(visible);
                float a=seed+t*.42f;
                var point=anchor+new Vector3(7*Cos(a),0,6*Sin(a));
                point.y=Max(Sand.Bed(point.x,point.z)+3.8f,Lerp(-5,bottom+6,Rand(seed+3))+1.3f*Sin(2*a));
                bool swim=point.y< -2.5f && (point-eye).sqrMagnitude<98*98;
                if(group.gameObject.activeSelf!=swim) group.gameObject.SetActive(swim);
                if(swim) group.SetPositionAndRotation(point,Quaternion.LookRotation(new Vector3(-7*Sin(a),2.6f*Cos(2*a),6*Cos(a))));
            }
        }

        void Glint(Vector3 p,float width,float height,Color color,float style=0)
        {
            var x=lens.right*width;
            var y=lens.up*height;
            int n=motes.Count;
            motes.Add(p-x-y); motes.Add(p-x+y); motes.Add(p+x+y); motes.Add(p+x-y);
            coordinates.Add(new Vector3(-1,-1,style)); coordinates.Add(new Vector3(-1,1,style));
            coordinates.Add(new Vector3(1,1,style)); coordinates.Add(new Vector3(1,-1,style));
            for(int j=0;j<4;j++) colors.Add(color);
            faces.Add(n); faces.Add(n+1); faces.Add(n+2); faces.Add(n+2); faces.Add(n+3); faces.Add(n);
        }
        void Particles(DriveSimulation s,Vector3 p,float t,float wet)
        {
            colors.Clear(); motes.Clear(); faces.Clear(); coordinates.Clear();
            if(wet>0)
            {
                foreach(var lamp in lamps)
                {
                    if(lamp.w<.5f) continue;
                    Vector3 source=lamp;
                    var offset=source-p;
                    float reach=InverseLerp(37,11,offset.magnitude)*InverseLerp(1.6f,4,offset.magnitude);
                    if(reach>0) Glint(source-offset.normalized*1.1f,4.6f,4.6f,
                        new Color(.015f,.72f,.84f,.27f*wet*reach),2);
                }
                var drift=Sounding.Flow(p,s.Tick);
                for(int i=0;i<640;i++)
                {
                    var q=new Vector3(234+Rand(i)*26+Sin(.4f*t+i)*2,-22+Rand(i+602)*19+t*.32f,639+Rand(i+1400)*24+2*Cos(t*.27f+i));
                    var d=q-p;
                    d.x=Repeat(d.x+13,26)-13; d.y=Repeat(d.y+9,18)-9; d.z=Repeat(d.z+12,24)-12;
                    q=p+d+drift*Sin(i+.43f*t);
                    float opacity=InverseLerp(11,4,d.magnitude)*InverseLerp(.55f,2,d.magnitude);
                    if(q.y<0 && opacity>.001f) Glint(q,.016f,.024f,new Color(.46f,.95f,1,.52f*opacity));
                }
            }
            if(s.Swimming || s.Active?.Motion.Water.Wet==true)
            {
                var boat=s.Active;
                var body=boat?.Body??s.Diver;
                for(int i=0;i<96;i++)
                {
                    float age=Repeat(t*(.74f+.32f*Rand(i+721))+Rand(i+500),1);
                    var pos=body.Transform(boat==null?new Vector3(.36f,1.54f,.1f):new Vector3(i%2==0?-1.25f:1.25f,1,-2));
                    pos+=new Vector3(Sin(i+t*2)*.43f,age*(2.4f+Rand(i)),Cos(i-t*2)*.52f)*age
                         -body.Velocity*age*(.38f+.16f*Rand(i+200));
                    float size=(1-age)*(.014f+.031f*Rand(i));
                    if(pos.y<.15f && (pos-p).sqrMagnitude>.6f)
                        Glint(pos,size,size*1.15f,new Color(.42f,.82f,1,.82f*(1-age)),1);
                }
            }
            dust.Clear(); dust.SetVertices(motes); dust.SetColors(colors); dust.SetUVs(0,coordinates); dust.SetTriangles(faces,0);
        }
        public void Dispose()
        {
            Shader.SetGlobalVector("_Sounding",Vector4.zero);
            System.Array.Clear(lamps,0,lamps.Length);
            Shader.SetGlobalVectorArray("_ReefLamps",lamps);
            foreach(var mesh in owned) Object.Destroy(mesh);
            Object.Destroy(suspended);
            Object.Destroy(root.gameObject);
        }
    }
}

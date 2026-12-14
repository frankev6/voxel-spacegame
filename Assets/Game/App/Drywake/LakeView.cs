using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    internal sealed partial class LakeView : System.IDisposable
    {
        readonly Transform root,lens,pack;
        readonly Material surface;
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Transform[] shoals=new Transform[19], cuttlefish=new Transform[12];
        readonly Transform[] roots=new Transform[200];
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

        internal LakeView(Transform parent,Transform camera,Material metal,Material smoke,Transform suitPack,ModelLibrary models,GameObject forge)
        {
            root=new GameObject("Sounding").transform;
            root.SetParent(parent,false);
            surface=metal;
            lens=camera;
            pack=suitPack;
            for(int i=0;i<4;i++)
            {
                var garden=Garden(i);
                for(int k=i;k<beds.Length;k+=4) beds[k]=Make(garden,Vector3.zero);
                for(int j=i;j<roots.Length;j+=4)
                {
                    // Vary species independently of the side of the channel.
                    float z=861+Rand(j+500)*206;
                    float x=110+(Rand(17*j+900)>.5f?1:-1)*(4+Rand(j*7)*Lerp(18,120,InverseLerp(864,1040,z)));
                    if(j>=132)
                    {
                        z=1288+Rand(13*j)*60;
                        x=110+(j%2==0?-1:1)*(11+Rand(j)*13);
                    }
                    else if(j>=102)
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
            var cuttle=Grazer();
            for(int i=0;i<cuttlefish.Length;i++) cuttlefish[i]=Make(cuttle,Vector3.zero);
            BuildForge(models,forge);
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

        // One shared shoal per species. The caudal stroke runs along
        // local Z, with different timing per fish and a rigid skull.
        static Mesh School(int kind)
        {
            var m=new ReefMesh();
            var flank=Ink(kind==1?0xef692e:kind==0?0x408391:0x9e3040);
            var stripe=Ink(kind==1?0xffc05a:kind==0?0xb1e6c9:0xff8444);
            var dorsal=Ink(0x253649);
            for(int i=0;i<24;i++)
            {
                float a=i*2.3999f;
                var p=new Vector3(Cos(a)*Rand(i*2)*3.2f,Sin(a)*Rand(i*11)*1.54f,(Rand(i+300)-.5f)*9);
                float k=.69f+.86f*Rand(i+43);
                float depth=kind==1?.32f:kind==0?.22f:.19f;
                m.Sway=new Vector4(.014f*k,a,5.4f,-33);
                m.Box(p,.16f*k,depth*k,.49f*k,flank);
                m.Box(p+Vector3.up*(depth*k*.39f),.135f*k,.11f*k,.44f*k,dorsal);
                m.Box(p-Vector3.up*(depth*k*.39f),.13f*k,.094f*k,.34f*k,Ink(0xffe4b6));
                m.Box(p+Vector3.forward*.24f*k,.14f*k,.163f*k,.14f*k,stripe);
                m.Box(p+new Vector3(0,.039f,.243f)*k,.155f*k,.064f*k,.061f*k,dorsal);
                m.Box(p+new Vector3(0,.042f,.253f)*k,.16f*k,.029f*k,.027f*k,Ink(0xa5f6e1,1));
                m.Box(p+new Vector3(0,.021f,-.037f)*k,.17f*k,.034f*k,.39f*k,stripe);
                for(int g=0;g<3;g++)
                    m.Box(p+new Vector3(0,.02f,.142f-.088f*g)*k,.176f*k,depth*.69f*k,.021f*k,dorsal);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Beam(p+new Vector3(.06f*s,-.022f,.09f)*k,p+new Vector3(.184f*s,-.11f,-.126f)*k,.034f*k,.12f*k,flank);
                    m.Beam(p+Vector3.back*.16f*k,p+new Vector3(0,s*depth*.76f,-.27f)*k,.046f*k,.109f*k,stripe);
                }
                m.Sway=new Vector4(.085f*k,a,5.4f,-33);
                m.Box(p-Vector3.forward*.30f*k,.092f*k,.12f*k,.21f*k,dorsal);
                for(int s=-1;s<=1;s+=2)
                    m.Beam(p-Vector3.forward*.35f*k,p+new Vector3(0,s*.161f,-.554f)*k,.053f*k,.103f*k,stripe);
            }
            return m.Bake("Splitfin");
        }

        // A reef grazer with overlapping mantle shields, a strip of exposed
        // gills, paired fins and long, flexible feelers under the beak.
        static Mesh Grazer()
        {
            var m=new ReefMesh();
            var shadow=Ink(0x23293c);
            var lip=Ink(0xffdf9e);
            var keel=Ink(0x497583);
            var scale=Ink(0xbf4331);
            for(int j=0;j<=20;j++)
            {
                float f=j/20f;
                float span=Sqrt(Max(0,1-Pow((f-.46f)*1.8f,2)));
                float y=.32f*Sin(f*PI)-.23f*f;
                var p=new Vector3(0,y,.91f-1.93f*f);
                m.Box(p,span*.98f,span*.56f,.12f,shadow);
                m.Box(p+Vector3.up*.22f*span,.84f*span,.42f*span,.123f,j%6==0?keel:scale);
                m.Box(p+Vector3.up*.41f*span,.56f*span,.147f*span,.118f,j%6==0?lip:Ink(0xe25a32));
                m.Box(p-Vector3.up*.255f*span,.66f*span,.174f*span,.13f,lip);
                for(int s=-1;s<=1;s+=2)
                {
                    var edge=p+new Vector3(.456f*s,.12f,0)*span;
                    m.Box(edge,.141f*span,.196f*span,.105f,j%6==0?lip:keel);
                    if(j%2==0) m.Box(edge+new Vector3(.044f*s,-.18f,0)*span,.069f,.134f,.058f,Ink(0xe76228));
                    if(j<=3 || j>=18) continue;
                    float l=Sin((j-3)*PI/15f);
                    var tip=edge+new Vector3(s*(.22f+.39f*l),-.11f,-.61f*l);
                    m.Sway=new Vector4(.11f*l,f*5,2.68f,-32);
                    m.Beam(edge,tip,.12f,.08f,j%3==0?lip:scale);
                    m.Box(tip,.13f,.083f,.13f,shadow);
                    m.Sway=default;
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                var temple=new Vector3(s*.31f,.14f,.712f);
                m.Box(temple,.22f,.23f,.39f,shadow);
                m.Box(temple+new Vector3(.067f*s,.017f,.13f),.111f,.097f,.17f,Ink(0xffad34,1));
                m.Box(temple+new Vector3(.068f*s,.017f,.16f),.12f,.103f,.029f,shadow);
                for(int j=0;j<4;j++)
                {
                    var tip=new Vector3(s*(.09f+j*.084f),-.12f,.78f-.082f*j);
                    for(int k=1;k<=17;k++)
                    {
                        float f=k/17f;
                        var next=tip+new Vector3(s*.013f,-.09f+.07f*f,.073f-.18f*f)*(1-j*.137f);
                        m.Sway=new Vector4(f*f*.22f,j+f*3,2.36f,-31);
                        m.Beam(tip,next,.056f-.029f*f,.063f-.034f*f,k%5==0?lip:j==0?scale:keel);
                        tip=next;
                    }
                }
                m.Sway=default;
            }
            return m.Bake("Ember cuttle");
        }

        internal void Present(Valley valley)
        {
            var s=valley.Sim;
            Vector3 p=lens.position;
            float t=s.Tick/60f;
            float wet=Sounding.Inside(p)?InverseLerp(.01f,-.15f,p.y):0;
            float cave=InverseLerp(1053,1092,p.z)*InverseLerp(135,87,Abs(p.x-110))*InverseLerp(-33,-59,p.y)*InverseLerp(1490,1450,p.z);
            float alarm=s.Dread;
            Shader.SetGlobalVector("_ForgeState",new Vector4(s.Maw.Alert,s.Maw.Aperture,s.Maw.Swallowed?1:0,0));
            Shader.SetGlobalVector("_Forge",new Vector4(Sounding.Heart.x,Sounding.Heart.y,Sounding.Heart.z,Sounding.Breath(s.Tick)));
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
            for(int i=0;i<cuttlefish.Length;i++)
            {
                float a=t*.94f+i*5.19f;
                float z=i<7?902+i*22:1060+(i-7)*39;
                var pos=new Vector3(Sounding.Channel(z)+(i%2==1?1:-1)*(4+i%4)+2*Sin(a*.35f),Max(-79,-6-i*i*.98f)+1.21f*Sin(a),z);
                cuttlefish[i].SetPositionAndRotation(pos,Quaternion.Euler(7*Sin(a),149+27*Sin(a*.58f)+59*(i%2),9*Cos(a)));
                cuttlefish[i].localScale=Vector3.one*(.95f+.16f*i);
            }
            OuterWater(valley,p,t);
            AnimateForge(s);
            Migrate(t);
            Particles(s,p,t,wet);
        }

        // Each slot visits one residue class of a fixed grid. Wrap only
        // beyond the extinction distance, leaving the dive route hand planted.
        void OuterWater(Valley valley,Vector3 eye,float t)
        {
            const int pitch=55;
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
                if(bottom> -10 || (x-eye.x)*(x-eye.x)+(z-eye.z)*(z-eye.z)>145*145)
                {
                    if(bed.gameObject.activeSelf) bed.gameObject.SetActive(false);
                    if(group.gameObject.activeSelf) group.gameObject.SetActive(false);
                    continue;
                }
                var anchor=new Vector3(x,bottom-.36f,z);
                bed.position=anchor;
                bed.localScale=Vector3.one*(1.24f+Rand(seed+2)*2.1f);
                bool visible=(anchor-eye).sqrMagnitude<131*131 && valley.Rocks.Solid(anchor);
                if(bed.gameObject.activeSelf!=visible) bed.gameObject.SetActive(visible);
                float a=seed+t*.42f;
                var point=anchor+new Vector3(7*Cos(a),0,6*Sin(a));
                point.y=Max(Sand.Bed(point.x,point.z)+3.8f,Lerp(-5,bottom+6,Rand(seed+3))+1.3f*Sin(2*a));
                bool swim=point.y< -2.5f && (point-eye).sqrMagnitude<131*131;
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
            if(wet>0 && s.Dread>.01f) VentBubbles(t,p,s.Dread*s.Maw.Alert);
            Jets(s,p,t);
            dust.Clear(); dust.SetVertices(motes); dust.SetColors(colors); dust.SetUVs(0,coordinates); dust.SetTriangles(faces,0);
        }
        // Spray detaches in world space. Old bubbles continue to drift after
        // braking, changing seats or removing an outlet in the workshop.
        struct Bubble
        {
            internal Vector3 start, launch;
            internal float born, life, size;
        }
        readonly Bubble[] spray=new Bubble[1024];
        int cursor;
        uint lastJetTick;

        internal JetOutlets Sockets;

        void Emit(Vector3 port,Vector3 axis,Vector3 velocity,float power,float radius,float t,int steps,
            JetOutlets.Port socket=null)
        {
            if(power<=0 || !Sounding.Submerged(port)) return;
            var u=Vector3.Cross(axis,Abs(axis.y)>.88f?Vector3.right:Vector3.up).normalized;
            var v=Vector3.Cross(axis,u);
            int perTick=1+RoundToInt(6*power);
            if(socket!=null) socket.Bubbles+=steps*perTick;
            for(int j=0;j<steps*perTick;j++)
            {
                int k=cursor;
                cursor=(cursor+1)%spray.Length;
                float delay=j/(60f*perTick);
                float a=Rand(k+355)*2*PI;
                var radial=(u*Cos(a)+v*Sin(a))*Sqrt(Rand(k+161));
                float size=Lerp(.012f,.076f,Rand(k+402)*Rand(k+71));
                spray[k]=new Bubble {
                    start=port+radial*radius-velocity*delay,
                    launch=axis*((4+10*power)*(.72f+.56f*Rand(k)))+radial*(1.1f+2.6f*power)+velocity*.53f,
                    born=t-delay, life=.27f+.49f*Rand(k+13), size=size*(.63f+.63f*power)
                };
            }
        }

        void Jets(DriveSimulation s,Vector3 eye,float t)
        {
            int steps=(int)System.Math.Min(s.Tick-lastJetTick,4u);
            lastJetTick=s.Tick;
            if(s.Swimming)
            {
                if(s.PackFlow.sqrMagnitude>.001f)
                {
                    var axis=-s.PackFlow.normalized;
                    for(int side=-1;side<=1;side+=2)
                    {
                        var socket=Sockets?.Pack(side);
                        Emit(socket?.Position ?? TurbineTrail.Port(pack,side),socket?.Direction ?? axis,
                            s.Diver.Velocity,.92f,.078f,t,steps,socket);
                    }
                }
                if(s.Tick%9<steps)
                    Emit(s.Diver.Position+Vector3.up*1.56f,Vector3.up,s.Diver.Velocity,.09f,.092f,t,1);
            }
            foreach(var ride in s.Rides)
            {
                var motion=ride.Motion;
                var water=motion.Water;
                if(!ride.Root || (!water.Wet && !motion.Boosting) || (ride.Body.Position-eye).sqrMagnitude>45*45) continue;
                foreach(var part in ride.Parts)
                {
                    if(part.Health<=0) continue;
                    if(part.Type!=GarageDesigns.Screw && !GarageDesigns.IsJet(part.Type)) continue;
                    var axis=GarageDesigns.ThrustAxis(part);
                    Vector3 outlet;
                    float power;
                    if(part.Type==GarageDesigns.Screw && water.Wet)
                    {
                        float drive=water.ScrewDrive(part);
                        if(Abs(drive)<.02f) continue;
                        axis*=Sign(drive);
                        outlet=part.Center-axis*.25f;
                        power=Abs(drive)*(water.Jetting?1:.22f);
                    }
                    else if(GarageDesigns.IsJet(part.Type) && motion.Boosting &&
                            (part.Type==GarageDesigns.JumpJet)==motion.Jumping)
                    {
                        outlet=GarageDesigns.Nozzle(part);
                        power=1;
                    }
                    else continue;
                    var socket=Sockets?.Jet(part);
                    var port=socket?.Position ?? ride.Root.TransformPoint(outlet);
                    Emit(port,socket?.Direction ?? -ride.Root.TransformDirection(axis),ride.VelocityAt(port),
                        power,.16f,t,steps,socket);
                }
            }

            for(int j=0;j<spray.Length;j++)
            {
                ref var b=ref spray[j];
                float age=t-b.born;
                if(age<0 || age>=b.life) continue;
                float f=age/b.life;
                var q=b.start+b.launch*((1-Exp(-age*4.2f))*.2381f);
                q+=new Vector3(.24f*Sin(j+12*t),age*2.8f,.19f*Cos(j-9*t))*f;
                if(q.y>0) continue;
                float d=(q-eye).sqrMagnitude;
                float a=InverseLerp(1.21f,4.3f,d)*InverseLerp(42*42,18*18,d)*(1-f*f);
                float r=b.size*(1+.56f*f);
                if(a>0) Glint(q,r,r*1.13f,new Color(.49f,.86f,1,.74f*a),1);
            }
        }

        public void Dispose()
        {
            Shader.SetGlobalVector("_Sounding",Vector4.zero);
            Shader.SetGlobalVector("_ForgeState",Vector4.zero);
            Shader.SetGlobalVector("_Forge",Vector4.zero);
            System.Array.Clear(lamps,0,lamps.Length);
            Shader.SetGlobalVectorArray("_ReefLamps",lamps);
            foreach(var mesh in owned) Object.Destroy(mesh);
            Object.Destroy(suspended);
            Object.Destroy(root.gameObject);
        }
    }
}

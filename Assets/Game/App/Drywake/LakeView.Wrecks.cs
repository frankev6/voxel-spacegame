using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    internal sealed partial class LakeView
    {
        // Only the compacted knot of machinery has mass. Swimmers can pass
        // through the trailing ribbons and collect each find from either side.
        void BuildWrecks(ModelLibrary art)
        {
            for(int k=0;k<Forge.Finds/3;k++)
            {
                var m=new ReefMesh();
                var knot=Forge.Wreck(k);
                var side=k%2==0?1:-1;
                var body=Forge.Drift(k)+new Vector3(-1.64f*side,k==1?1.06f:.36f,.84f);
                Wreckage(art,m,k,knot);
                Traveller(art,m,k,body,knot,side);
                // Strands converge on the swallowed material, not on the
                // player route. Reach all the way back into a stomach fold.
                bool fromBelow=k==1 || k==2;
                var origin=knot+new Vector3(side*(3+k),0,k-1);
                var col=Forge.At(FloorToInt((origin.z-Forge.Throat)*.5f),RoundToInt((origin.x-Forge.X)/Forge.Pitch));
                origin.y=fromBelow?col.Floor-1:col.Roof+1;
                var reach=k switch
                {
                    0=>new Vector3(.38f,1.65f,1.38f),
                    1=>new Vector3(-2.73f,-1.63f,1.41f),
                    2=>new Vector3(1.57f,-3.82f,-.69f),
                    _=>new Vector3(-.22f,4.04f,1.12f)
                };
                var lip=knot+reach;
                var sag=Vector3.Lerp(origin,lip,.6f)+new Vector3(-side*2,-1.7f,1.48f);
                m.Tube(origin,sag,lip,1.28f,.24f,Blood,17,12);
                int strands=k switch {0=>6,1=>10,2=>4,_=>7};
                for(int i=0;i<strands;i++)
                {
                    float a=i*2.4f+k;
                    var curl=new Vector3(Cos(a),0,Sin(a));
                    var end=knot+curl*.78f;
                    var start=lip+curl*.19f;
                    var tint=i%3==0?Shell(0xd8755b):Shell(0x953e42);
                    m.Tube(origin+curl*1.15f,sag+curl*(.38f+Rand(i)),start,.31f,.058f,tint,17);
                    var curve=Vector3.Lerp(lip,knot,fromBelow?.56f:.14f)+curl*(1.01f+Rand(i+30));
                    m.Tube(start,curve,end,.16f,.045f,tint,14);
                    // Rows of soft adhesive pads on the inner side of the tendril.
                    for(int n=1;n<8;n++)
                    {
                        float t=.11f*n;
                        float r=.12f-.044f*t;
                        var pad=Vector3.Lerp(Vector3.Lerp(start,curve,t),Vector3.Lerp(curve,end,t),t)-curl*r;
                        m.Egg(pad,new Vector3(r,.8f*r,r),n%3==0?Clay:Shell(0xb34742),7);
                    }
                    m.Tube(end,knot+curl*1.26f-Vector3.up*1.7f,knot-curl*.35f-Vector3.up*.51f,.064f,.014f,tint);
                    for(int j=0;j<4;j++)
                    {
                        float sz=.063f+.069f*Rand(12*i+j);
                        var bud=end+new Vector3(.11f*Sin(j),j*.085f,.091f*Cos(j));
                        m.Egg(bud,Vector3.one*sz,j==2?Clay:Rust,7);
                    }
                }
                m.Tube(lip,body+new Vector3(-side,fromBelow?-2.71f:3.4f,.65f),body,.094f,.039f,Shell(0xcd7162));
                // Scraps trapped on one side of the knot. The opposite side gives a
                // clean sightline to the tag, pressure cell and spilled enamel.
                Flotsam(m,k,knot,side,fromBelow?-1:1);
                if(k==1 || k==3)
                    FishBones(m,knot+new Vector3(1.03f*side,k==1?-1.26f:1.35f,.14f),side,k);
                Make(m.Bake("Swallowed wreckage "+k),Vector3.zero);
            }
            for(int i=0;i<finds.Length;i++)
            {
                var m=new ReefMesh();
                Relic(m,i);
                finds[i]=Make(m.Bake(Forge.Label(i)),Forge.Find(i));
                finds[i].localRotation=Quaternion.Euler(-15,22*Sin(i*2),19*Cos(i*3));
            }
        }

        static void Flotsam(ReefMesh m,int k,Vector3 p,int side,int sign)
        {
            var iron=Ink(0x35445c);
            var brass=Ink(0xc69043);
            var paint=Ink(k switch {0=>0xea5c2b,1=>0x349996,2=>0xc7a456,_=>0xcd493c});
            var canvas=Ink(0xd6bb8d);
            var hook=p+new Vector3(side*(1.25f+.26f*k),sign*(1.68f-.41f*k),.51f);
            var end=hook+new Vector3(side*.32f,-1.19f,.61f);
            m.Tube(p,p+new Vector3(side*.3f,-1,0),hook,.047f,.025f,iron);
            m.Tube(p,p+new Vector3(-side,-1.8f,1.43f),end,.019f,.021f,brass);
            // Broken ventilator, hose, harness loops and loose hull scales.
            var axis=(hook-end).normalized;
            m.Tube(hook,end+axis*.6f,end,.209f,.197f,paint,6,16);
            for(int i=0;i<7;i++)
            {
                var q=Vector3.Lerp(hook,end,i/6f);
                m.Tube(q,q+.02f*axis,q+.044f*axis,.229f,.229f,i%3==0?brass:iron,2,14);
            }
            for(int i=0;i<7;i++)
            {
                var r=new Vector3(side*(.41f+.77f*Rand(42*k+i)),.73f*Cos(i+k),Sin(2*i+k));
                var a=hook+r;
                var b=a+new Vector3(.16f,.48f*sign,-.13f);
                var tint=i%3==0?paint:i%2==0?canvas:iron;
                m.Beam(a,b,.26f,.067f,tint);
                m.Beam(a,a+(b-a)*.23f,.27f,.072f,iron);
                m.Tube(a,hook+Vector3.up*(sign*(.44f+.11f*i)),hook,.017f,.031f,Blood,8,5);
                if(i%2==0) m.Tube(b,b+Vector3.up*.24f,a+Vector3.right*.12f,.018f,.009f,brass,9,5);
            }
            m.Tube(end,end+new Vector3(.43f,-1.17f,.04f),p,.053f,.027f,iron,12,7);
        }

        static void FishBones(ReefMesh m,Vector3 p,int side,int k)
        {
            float size=.78f+Rand(k+73)*.68f;
            var rot=Quaternion.Euler(15,k*14,k==1?-69:23);
            Vector3 P(float u,float y,float z)=>p+rot*new Vector3(side*u,y+.28f*Sin(u*3+k),z+.2f*u*u)*size;
            var ivory=Shell(0xd8b187);
            var head=P(0,0,0);
            m.Egg(head,new Vector3(.32f,.24f,.22f)*size,ivory);
            for(int s=-1;s<=1;s+=2)
            {
                m.Egg(head+rot*new Vector3(0,.045f,.17f*s)*size,new Vector3(.096f,.09f,.082f)*size,Soot);
                m.Tube(head,head+rot*new Vector3(-.18f*side,-.36f,.18f*s)*size,
                    head+rot*new Vector3(-.54f*side,-.17f,0)*size,.08f,.021f,ivory);
            }
            for(int j=1;j<=(k==1?9:16);j++)
            {
                float u=.108f*j,r=(18-j)/17f;
                var v=P(u,0,0);
                m.Beam(P(u-.108f,0,0),v,.106f*r,.1f*r,ivory);
                m.Egg(v,Vector3.one*(.084f*r*size),Bone,7);
                if(j<3 || j==6 || j>12) continue;
                for(int s=-1;s<=1;s+=2)
                    m.Tube(v,P(u,-.13f,.52f*s*r),P(u+.13f,-.71f*r,.062f*s),.038f*r,.009f,ivory,6,5);
            }
            if(k==1) return; // Only the upper rib cage survived.
            for(int i=-4;i<=4;i++)
                m.Tube(P(1.7f,0,0),P(1.89f,.056f*i,0),P(1.91f+.07f*Abs(i),.101f*i,0),.023f,.006f,ivory,5,5);
        }

        void Wreckage(ModelLibrary art,ReefMesh m,int k,Vector3 p)
        {
            var rot=Quaternion.Euler(23*Cos(k),-26*Sin(k+2),31-28*k);
            Vector3 P(float x,float y,float z)=>p+rot*new Vector3(x,y,z)*Forge.WreckRadius;
            Vector3 Rim(float a,float r,float z)=>P(r*Cos(a),r*Sin(a),z);
            void Scrap(int type,Vector3 at,Quaternion turn)=>art.Show(type.ToString(),root,at).localRotation=rot*turn;
            var iron=Ink(0x426177);
            var brass=Ink(0xda8b47);
            var salt=Ink(0x97b3ae);
            if(k==0)
            {
                // Senn tied a tow line to a tooth. The whole fang came out.
                Scrap(GarageDesigns.Wheel,p,Quaternion.Euler(0,90,0));
                m.Tube(P(-.51f,-.93f,.54f),P(-.22f,1.65f,-.81f),P(1.04f,1.29f,-.81f),.34f,.009f,Bone,18,13);
                for(int j=0;j<3;j++)
                {
                    float y=.09f*j;
                    m.Tube(P(-.63f,.06f+y,.1f),P(-.25f,.06f+y,-.52f),P(.05f,.17f+y,-.22f),.054f,.052f,iron);
                }
                m.Tube(P(-.25f,.17f,-.25f),P(-1.22f,.72f,-.47f),P(-.65f,-.67f,-.24f),.052f,.052f,brass);
                m.Tube(P(-.65f,-.67f,-.24f),P(.92f,-1.32f,-.71f),P(.69f,.39f,.14f),.052f,.052f,brass);
            }
            else if(k==1)
            {
                // The cabin split around Ivo's empty seat. The restraints
                // have sprung out through the missing front of the canopy.
                Scrap(GarageDesigns.Chair,P(0,-.21f,0),Quaternion.Euler(0,180,0));
                for(int s=-1;s<=1;s+=2)
                {
                    Scrap(GarageDesigns.Trim,P(.61f*s,.02f,.35f),Quaternion.Euler(87,0,13*s));
                    m.Tube(P(.55f*s,-.67f,.21f),P(1.31f*s,1.11f,.58f),P(.12f*s,1.02f,.21f),.114f,.082f,iron);
                    m.Tube(P(.12f*s,1.02f,.21f),P(.49f*s,1.19f,-.43f),P(.75f*s,.71f*s,-.61f),.086f,.045f,salt);
                    m.Tube(P(.24f*s,.45f,0),P(.72f*s,.21f,-.88f),P(.43f*s,-.58f,-.39f),.043f,.047f,brass);
                }
            }
            else
            {
                // Lin's crushed listening dish and Orr's fouled impeller.
                bool dish=k==2;
                Scrap(dish?GarageDesigns.Locker:GarageDesigns.Screw,P(0,0,dish?.35f:-.49f),Quaternion.identity);
                if(!dish) Scrap(GarageDesigns.Jet,P(.12f,0,.29f),Quaternion.Euler(2,5,19));
                for(int j=0;j<24;j++)
                {
                    float a=j*PI/12,b=a+PI/12;
                    float z=dish?-.44f:-.26f;
                    var lip=Rim(a,.89f,z);
                    if(j==4 || j==5 || j==16) continue;
                    m.Beam(lip,Rim(b,.89f,z),.11f,.14f,j%3==1?brass:iron);
                    if(dish)
                    {
                        m.Tube(P(0,0,.07f),Rim(a,.68f,.09f),lip,.054f,.026f,j%2==0?brass:salt,7,6);
                        if(j%6==0) m.Beam(lip,P(0,0,-.76f),.033f,.036f,salt);
                    }
                    else if(j%3==0)
                    {
                        m.Tube(Rim(a,.17f,-.66f),Rim(a,.72f,-.53f),Rim(a+.43f,.76f,z),.095f,.05f,brass);
                        m.Beam(lip,Rim(a,.78f,.42f),.083f,.3f,iron);
                    }
                }
                if(dish)
                {
                    m.Egg(P(0,0,-.74f),new Vector3(.17f,.16f,.18f),brass);
                    // Two hydrophones drift out of a ripped conduit.
                    for(int s=-1;s<=1;s+=2)
                    {
                        var tip=P(1.48f+.37f*s,-.81f+.33f*s,.41f);
                        m.Tube(P(.41f,.21f,.36f),P(1.75f,1.17f+s*.44f,.25f),tip,.036f,.024f,iron,15);
                        m.Egg(tip,new Vector3(.149f,.194f,.143f),brass);
                        m.Egg(tip+rot*Vector3.down*.084f,new Vector3(.164f,.078f,.161f),iron);
                        m.Egg(tip+rot*Vector3.down*.13f,new Vector3(.086f,.086f,.086f),salt);
                    }
                }
            }
        }

        void Traveller(ModelLibrary art,ReefMesh m,int k,Vector3 p,Vector3 knot,int side)
        {
            // Pose from the same shoulder, elbow, hip and knee pivots as
            // DiverView. Some suits are inverted in the digestive threads.
            var body=new GameObject("Lost traveller "+(k+1)).transform;
            body.SetParent(root,false);
            float roll=k switch {0=>26,1=>-82,2=>132,_=>-43};
            body.SetPositionAndRotation(p,Quaternion.Euler(-9+6*k,180+19*side,roll));
            void Place(string key,Vector3 pivot,Vector3 target,Quaternion turn)
            {
                var part=art.Show(key,body,target-turn*pivot);
                part.localRotation=turn;
            }
            var waist=Vector3.up*.893f;
            var bend=Quaternion.Euler(17+9*k,-11*side,7*side);
            Place("pelvis",waist,Vector3.zero,Quaternion.identity);
            foreach(string piece in new[]{"chest","collar","strap-1","strap1"})
                Place(piece,waist,Vector3.zero,bend);
            for(int s=-1;s<=1;s+=2)
            {
                var shoulder=new Vector3(.298f*s,1.342f,0);
                var elbow=new Vector3(.351f*s,1.053f,-.02f);
                var anchor=bend*(shoulder-waist);
                var arm=Quaternion.Euler(-14-19*Sin(k+s),5*s,s*(s==side?78+17*k:21));
                Place("arm"+s,shoulder,anchor,arm);
                Place("cap"+s,shoulder,anchor,arm);
                var sleeve=arm*Quaternion.Euler(-13-22*Cos(k),0,-8*s);
                foreach(string key in new[]{"sleeve","glove"})
                    Place(key+s,elbow,anchor+arm*(elbow-shoulder),sleeve);
                var hip=new Vector3(.119f*s,.893f,0);
                var knee=new Vector3(.141f*s,.546f,.105f-s*.118f);
                var thigh=Quaternion.Euler(s==side?-48-10*k:-14,12*s,14*s);
                Place("thigh"+s,hip,hip-waist,thigh);
                var shin=thigh*Quaternion.Euler(31+24*Sin(k+s),0,-5*s);
                foreach(string key in new[]{"shin","knee","boot"})
                    Place(key+s,knee,hip-waist+thigh*(knee-hip),shin);
            }
            var head=body.TransformPoint(bend*Vector3.up*.724f);
            // Let the skull hang out of the open collar. Keep the face visible
            // from the approach even on the inverted suits.
            var tilt=body.rotation*bend*Quaternion.Euler(11-6*k,side*12,-side*18);
            Vector3 H(float x,float y,float z)=>head+tilt*new Vector3(x,y,z);
            var bone=Shell(0xe5ccab);
            m.Egg(head,new Vector3(.156f,.16f,.155f),bone,16);
            for(int i=0;i<4;i++)
            {
                var a=H(-.031f*i,.143f-.012f*i,.04f);
                var b=H(-.034f*i-.022f,.117f-.012f*i,.09f);
                m.Tube(a,a+Vector3.up*.015f,b,.006f,.003f,Soot,3,5);
            }
            m.Egg(H(0,-.081f,.089f),new Vector3(.095f,.078f,.064f),bone);
            for(int s=-1;s<=1;s+=2)
            {
                m.Egg(H(.064f*s,.006f,.124f),new Vector3(.054f,.052f,.043f),Coal);
                m.Tube(H(.025f*s,.062f,.15f),H(.078f*s,.085f,.152f),H(.132f*s,.041f,.073f),.02f,.018f,bone,6);
                m.Tube(H(.127f*s,-.022f,.044f),H(.14f*s,-.167f,.097f),H(0,-.164f,.131f),.029f,.018f,bone,7);
            }
            m.Egg(H(0,-.063f,.154f),new Vector3(.023f,.027f,.018f),Soot,7);
            for(int j=-3;j<=3;j++)
                if(j!=k-3) m.Egg(H(j*.019f,-.117f,.144f-.002f*j*j),new Vector3(.011f,.022f,.012f),Bone,6);

            // A torn umbilical still connects the separated helmet to its suit.
            var helmet=p+new Vector3(-side*(.96f+.07f*k),.58f*Cos(k*2),.17f);
            Place("helmet",Vector3.up*1.65f,body.InverseTransformPoint(helmet),Quaternion.Euler(54,26+k*39,67));
            var buckle=body.TransformPoint(bend*new Vector3(.18f*side,.27f,0));
            var slack=p+new Vector3(-1.03f*side,-1.55f,.27f);
            m.Tube(buckle,slack,helmet,.046f,.03f,Ink(0x304757),15);
            m.Tube(buckle,slack+Vector3.up*.23f,helmet,.014f,.016f,Ink(0xe68c4e),15,5);
            m.Tube(knot,Vector3.Lerp(knot,p,.47f)+new Vector3(-.74f*side,-1.5f,.37f),p,.11f,.035f,Blood);
            for(int i=0;i<3;i++)
            {
                var end=p+new Vector3(-side*(.35f+.17f*i),-1.7f+.15f*i,-.24f);
                m.Tube(p,knot-Vector3.up*(1.4f-.34f*i),end,.037f,.009f,Shell(0xd68e77),12,5);
            }
        }

        static void Relic(ReefMesh m,int i)
        {
            var metal=Ink(0xa7c7d9);
            var dark=Ink(0x314358);
            var brass=Ink(0xd6873f);
            if(i%3==0)
            {
                // Paired tags and the links of a broken chain.
                m.Tube(new Vector3(-.108f,.16f,0),new Vector3(0,.54f,0),new Vector3(.108f,.16f,0),.026f,.026f,brass);
                m.Box(Vector3.zero,.32f,.38f,.081f,brass);
                for(int s=-1;s<=1;s+=2)
                {
                    var y=Vector3.up*(.181f*s);
                    m.Tube(y-Vector3.right*.117f,y,y+Vector3.right*.117f,.043f,.043f,brass,2);
                }
                m.Box(Vector3.zero,.26f,.35f,.094f,Gold);
                m.Beam(new Vector3(-.08f,.17f,.14f),new Vector3(-.26f,-.16f,.15f),.197f,.064f,metal);
                for(int j=0;j<4;j++) m.Box(Vector3.up*(.081f-.052f*j),j<=i/3?.169f:.081f,.023f,.102f,dark);
                for(int j=0;j<7;j++) m.Egg(new Vector3(-.21f+.022f*j,.27f+.11f*Sin(.33f*j),.11f),Vector3.one*.024f,metal,6);
            }
            else if(i%3==1)
            {
                for(int j=0;j<5;j++)
                {
                    var r=new Vector3(Cos(2*PI*j/5),0,Sin(2*PI*j/5))*.144f;
                    var dy=Vector3.up*.31f;
                    m.Tube(r-dy,r,r+dy,.071f,.071f,Frost,2);
                    m.Beam(1.47f*r-dy,1.47f*r+dy,.04f,.041f,metal);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    var y=Vector3.up*s;
                    m.Tube(y*.255f,y*.302f,y*.35f,.25f,.235f,dark,2,16);
                    m.Tube(y*.35f,y*.363f,y*.376f,.242f,.239f,brass,2,16);
                    m.Egg(y*.33f,new Vector3(.22f,.1f,.22f),metal);
                    m.Egg(y*.385f,new Vector3(.108f,.06f,.108f),Frost);
                }
            }
            else
            {
                // A smear over the rim shows the actual recovered paint.
                var swatch=Ink((i/3) switch {0=>0xd9f2fc,1=>0x78d142,2=>0x8761ff,_=>0xff4a0b},0);
                var dy=Vector3.up;
                m.Tube(-dy*.26f,Vector3.zero,dy*.26f,.24f,.262f,swatch,2,16);
                m.Tube(-dy*.064f,Vector3.zero,dy*.061f,.256f,.262f,Pore(0xff77bf),2,16);
                for(int s=-1;s<=1;s+=2)
                {
                    var y=dy*s;
                    m.Tube(y*.205f,y*.236f,y*.267f,.267f,.269f,metal,2,16);
                    m.Egg(y*.243f,new Vector3(.255f,.05f,.255f),s>0?swatch:dark,16);
                }
                m.Tube(-Vector3.right*.269f,dy*.84f,Vector3.right*.269f,.018f,.018f,brass,16);
                for(int j=0;j<3;j++)
                {
                    var r=new Vector3(Sin(.35f*j),0,-Cos(.35f*j));
                    m.Tube(r*.18f+dy*.283f,r*.31f+dy*.35f,r*.26f+dy*(.08f+.044f*j),.046f,.022f,swatch);
                }
            }
        }
    }
}

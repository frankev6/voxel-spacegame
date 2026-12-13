using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    // The skull straddles the playable opening. Only the jaws, pupils and
    // gills move. Keep the passage and the camps in fixed world space.
    internal sealed partial class LakeView
    {
        Transform crown,mandible,eyes;
        readonly Transform[] gills=new Transform[2];
        readonly Transform[] finds=new Transform[Forge.Finds];
        static readonly Color32 Rust=Shell(0xb44627), Clay=Shell(0xe6753b), Soot=Shell(0x271b32);
        static readonly Color32 Bone=Shell(0xffdea0), Blood=Shell(0x662133), Coal=Shell(0x131225);
        static readonly Color32 Ember=Pore(0xff5320), Gold=Pore(0xffc061), Frost=Pore(0x58fff9);
        readonly Vector3[] vents=new Vector3[17];
        const int Chitin=10, Lumen=11;

        static Color32 Shell(int hex) => Ink(hex,Chitin);
        static Color32 Pore(int hex) => Ink(hex,Lumen);

        // Step the limbs and horns in two planes so even a long tusk has a
        // worn leading edge and a darker root. Lengths are in local metres.
        static void Spine(ReefMesh m,Vector3 a,Vector3 bend,Vector3 b,
            float width,Color32 baseTint,Color32 tip,int steps=13)
        {
            var prev=a;
            for(int i=1;i<=steps;i++)
            {
                float f=i/(float)steps;
                var q=Vector3.Lerp(a,b,f)+bend*(4*f*(1-f));
                float w=width*(1.07f-.99f*f);
                m.Beam(prev,q,w,w*.81f,i<steps*.38f?baseTint:tip);
                if(i%4==1) m.Beam(prev,Vector3.Lerp(prev,q,.25f),w*1.1f,w*.92f,baseTint);
                prev=q;
            }
        }

        static void Shield(ReefMesh m,Vector3 centre,float w,float h,float depth,Color32 tone)
        {
            for(int j=-7;j<=7;j++)
            {
                float a=j/7.55f;
                float k=Sqrt(1-a*a);
                var p=centre+Vector3.forward*(depth*a*.5f);
                m.Box(p,w*k,h*k*.77f,.071f*depth,tone);
                m.Box(p,w*k*.77f,h*k,.072f*depth,tone);
            }
        }

        void BuildForge(ModelLibrary models)
        {
            BuildPassage();
            BuildJaws();
            BuildCamps(models);
            var head=new ReefMesh();
            var pupils=new ReefMesh();
            // The crest leans to one side, with a broken right tine. Leave
            // open water between the legs, hooks, vents and skull.
            var origin=Forge.Face;
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 P(float x,float y,float z)=>origin+new Vector3(x*s,y,z);
                for(int k=0;k<3;k++)
                {
                    var hip=P(31,6,19+10*k);
                    var knee=P(49+7*k,23-9*k+4*s,1+13*k);
                    var foot=P(39+14*k,-39,-21+14*k);
                    Spine(head,hip,Vector3.up*6,knee,13,Rust,Blood);
                    Spine(head,knee,new Vector3(13*s,0,-6),foot,10,Rust,Clay,19);
                    Shield(head,knee,11,9,13,Rust);
                    for(int i=0;i<4;i++)
                    {
                        float f=i*.1f;
                        var tip=Vector3.Lerp(knee,foot,f)+new Vector3(s*(2+39*f),1,-12*f);
                        Spine(head,tip,new Vector3(0,-2,0),tip+new Vector3((10-i)*s,6-i,-7),2.45f,Clay,Bone,8);
                    }
                }
                // Exposed chitin crescents curl around a hole through to
                // the backlit water. The horn roots disappear into the bed.
                Spine(head,P(29,-19,3),new Vector3(17*s,-1,-10),P(39,19,-8),6,Clay,Bone,24);
                Spine(head,P(24,-9,1),new Vector3(9*s,-1,-8),P(21,10,-20),4.6f,Clay,Bone,21);
                Spine(head,P(32,18,12),new Vector3(17*s,9,-9),P(40,53+9*s,3),7.3f,Rust,Clay,23);
                Spine(head,P(27,24,12),new Vector3(7*s,1,-11),P(20,47-7*s,-6),5,Rust,Bone,18);
                for(int j=0;j<7;j++)
                {
                    float x=24+1.89f*j;
                    var a=P(x,9+1.13f*j,4+.92f*j);
                    Spine(head,a,new Vector3(s*1.43f,6,-6),a+new Vector3((10+j)*s,12+j,-4+j),3.5f,Blood,Rust);
                }
                // Crown splinters break up the silhouette even when the
                // tips of the great horns are outside the field of view.
                for(int i=0;i<5;i++)
                {
                    float f=i/4f;
                    var basePoint=P(10+12*f,16+6*f,6);
                    var tip=P(3+10*f,27+18*f+4*s,-16+10*f);
                    Spine(head,basePoint,new Vector3(-4*s,6,4),tip,4.9f,Rust,i==3?Bone:Clay,17);
                }
                Shield(head,P(29,5,10),16,34,19,Blood);
                Shield(head,P(28,6,4),14,23,10,Rust);
                for(int i=0;i<4;i++)
                {
                    var socket=P(22.6f+2.67f*i,10+i*1.32f,-1.3f+.7f*i);
                    head.Box(socket,3.76f,4.6f,5.2f,Soot);
                    head.Box(socket+Vector3.up*2,3.81f,1.12f,6.05f,Clay);
                    pupils.Box(socket+Vector3.back*2.71f,2.02f-.21f*i,1.75f,.48f,Gold);
                    pupils.Box(socket+Vector3.back*3,.45f,1.76f,.26f,Coal);
                }
                var frill=new ReefMesh();
                for(int j=0;j<16;j++)
                {
                    var a=P(25+Sin(j*.32f)*4,6-j*.81f,0);
                    var b=P(54+8*Sin(.25f*j),6-j*1.43f,-10+5*Cos(.19f*j));
                    Spine(frill,a,new Vector3(s*2,3,-6),b,1.36f,Rust,j%4==0?Bone:Clay,15);
                    if(j%3==1) frill.Box(b,.44f,.37f,.71f,Ember);
                }
                gills[(s+1)/2]=Make(frill.Bake("Rakers"),Vector3.zero);
                for(int j=0;j<4;j++)
                {
                    var a=P(24+j*.6f,-7-j,0);
                    var b=P(15+j*5,-22+4*j,-22-3*j);
                    Spine(head,a,new Vector3(2*s,-5,-2),b,1.19f,Blood,Clay,18);
                    head.Box(b,.62f,.48f,.66f,Gold);
                }
            }
            for(int i=0;i<vents.Length;i++)
            {
                float x=(i-8)*3.65f;
                float h=11+Rand(i+49)*16+7*Cos(i*.73f);
                var p=origin+new Vector3(x,25-Abs(x)*.5f,18+Rand(81+i)*17);
                for(int k=0;k<11;k++)
                {
                    float u=k*.1f,w=(5.8f-2*u)*(k==10?1.26f:1);
                    var q=p+new Vector3(x*.58f*u,u*h,6*u*u);
                    head.Box(q,w,3.45f,w,k%3==0?Rust:Soot);
                    head.Box(q+Vector3.back*(w*.51f),w*.28f,2.64f,.33f,k==10?Ember:Blood);
                    if(k==10)
                    {
                        vents[i]=q+Vector3.up*1.81f;
                        head.Box(vents[i],w*.81f,.21f,w*.8f,Ember);
                    }
                }
            }
            Make(head.Bake("Forge  /  hooked crown"),Vector3.zero);
            eyes=Make(pupils.Bake("Forge  /  waking"),Vector3.zero);
        }

        void BuildJaws()
        {
            for(int s=-1;s<=1;s+=2)
            {
                var m=new ReefMesh();
                for(int j=-16;j<=16;j++)
                {
                    float side=Abs(j)/16f;
                    float x=Forge.X+Forge.Pitch*j;
                    float line=Forge.Seam(j);
                    float bow=3.1f*(1-side*side);
                    var p=new Vector3(x,line,Forge.Lip+4);
                    // A second seal behind the interlocking teeth prevents
                    // light leaking from the throat when the mouth is shut.
                    m.Box(p+new Vector3(0,s*15,2.1f),1.27f,30,4.1f,Blood);
                    float root=Forge.Bite(j)+1.4f;
                    var gum=p+new Vector3(0,s*(root+3.1f),-1.5f+side*.8f-bow*.72f);
                    m.Box(gum,1.32f,6.55f,6.29f,j%5==2?Blood:Rust);
                    m.Box(gum+new Vector3(0,-s*2.27f,-3.06f),1.29f,1.29f,.94f,Clay);
                    float tall=8+2*Cos(j*.47f)+Rand(j+91)*4;
                    m.Box(gum+new Vector3(0,s*tall*.58f,1.52f),1.31f,tall,6.34f,j%3==0?Rust:Blood);
                    if(j%3==1 || j%4==-1)
                        m.Box(gum+new Vector3(0,s*1.24f,-3.26f),.31f,2.62f,.27f,Ember);
                    float fang=Forge.Bite(j);
                    var a=p+new Vector3(.17f*s,root*s,-3+side-bow*.72f);
                    var tooth=p+new Vector3(-.25f*s,-fang*s,-3.94f+side*2+s*1.16f-bow*.51f);
                    Spine(m,a,Vector3.back*(.42f+.24f*fang),tooth,.83f+.09f*fang,Clay,Bone,9);
                    Spine(m,a+Vector3.forward*3,Vector3.back*.4f,
                        tooth+new Vector3(.21f,1.51f*s,3.81f),.78f,Blood,Clay,6);

                    // On the tongue side the folds run into a second row of
                    // recurved teeth. The seal sits in shadow behind them.
                    for(int k=0;k<5;k++)
                    {
                        float depth=.74f+1.16f*Cos(k*1.54f+j*.33f)+1.09f*Rand(j*8+k);
                        var fold=p+new Vector3(0,(2.5f+3.4f*k)*s,3.6f+depth*.35f);
                        m.Box(fold,1.29f,4.85f,1.8f+depth,k%2==0?Blood:Shell(0x913243));
                        if((k+j)%6==0)
                            m.Box(fold+Vector3.forward*(1+depth*.51f),.36f,.68f,.22f,Ember);
                    }
                    var rootIn=p+new Vector3(.17f*s,(fang+1.8f)*s,5);
                    var tipIn=p+new Vector3(-.35f*s,-(fang-.47f)*s,4.7f+.75f*s);
                    Spine(m,rootIn,Vector3.forward*1.32f,tipIn,1.12f,Rust,Bone,9);
                }
                var piece=Make(m.Bake(s>0?"Upper jaw":"Lower jaw"),Vector3.zero);
                if(s>0) crown=piece;
                else mandible=piece;
            }
        }


        void BuildPassage()
        {
            // Only emit the occupied columns. The ring of the oesophagus,
            // the bend and the expanded stomach all use the same section.
            var m=new ReefMesh();
            for(int row=0;row<Forge.Rows;row++)
            {
                float z=Forge.Throat+row*2+1;
                for(int j=-Forge.Half;j<=Forge.Half;j++)
                {
                    var c=Forge.At(row,j);
                    if(!c.Exists) continue;
                    float x=Forge.X+j*Forge.Pitch;
                    float w=Forge.Pitch+.012f;
                    float seed=Rand(row*97+j);
                    bool rib=row%5==2;
                    var tissue=Shell(rib?0x993037:seed>.7f?0x5e2030:seed>.34f?0x732436:0x451b32);
                    if(!c.Hollow)
                    {
                        m.Box(new Vector3(x,(c.Hi+c.Lo)*.5f,z),w,c.Hi-c.Lo,2.01f,row==0?Rust:tissue);
                        continue;
                    }
                    m.Box(new Vector3(x,(c.Roof+c.Hi)*.5f,z),w,c.Hi-c.Roof,2.01f,tissue);
                    m.Box(new Vector3(x,(c.Floor+c.Lo)*.5f,z),w,c.Floor-c.Lo,2.01f,tissue);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var p=new Vector3(x,s>0?c.Roof:c.Floor,z);
                        if(rib) m.Box(p+Vector3.up*(s*.21f),w,.53f,1.71f,seed>.37f?Clay:Blood);
                        if((j+row*s)%9==0 || rib && seed>.67f)
                            m.Box(p,.42f,.21f,1.66f,seed>.37f?Ember:Rust);
                        if(s==1 && row>13 && seed>.89f)
                        {
                            var end=p+new Vector3(.36f,-1-6*Rand(row+j),.64f);
                            Spine(m,p,Vector3.left*.43f,end,.42f,Blood,Rust,7);
                            m.Box(end,.28f,.42f,.31f,Gold);
                        }
                    }
                }
                if(row%3!=0 || row>21) continue;
                var centre=Forge.Spine(z);
                // Paired cool nodules point back out. They can be followed
                // through both bends without bringing up the bearings.
                for(int side=-1;side<=1;side+=2)
                {
                    int j=RoundToInt((centre.x-Forge.X)/Forge.Pitch)+3*side;
                    var c=Forge.At(row,j);
                    var p=new Vector3(Forge.X+j*Forge.Pitch,c.Floor+.14f,z);
                    m.Box(p,.88f,.27f,1.25f,Soot);
                    m.Box(p+Vector3.up*.19f,.51f,.15f,.79f,Frost);
                    m.Box(p+new Vector3(0,.18f,-.53f),.21f,.14f,.31f,Frost);
                }
            }
            Make(m.Bake("Forge  /  gullet"),Vector3.zero);
        }

        void BuildCamps(ModelLibrary art)
        {
            var bank=new ReefMesh();
            var iron=Ink(0x48566c);
            var amber=Ink(0xffc046);
            var canvas=Ink(0xdbc5a0);
            for(int k=0;k<4;k++)
            {
                var p=Forge.Camp(k);
                int side=k%2==0?1:-1;
                // The remains of the same exploration team are wedged
                // into four ledges. A lost line still rises from each one.
                for(int i=-5;i<=5;i++)
                {
                    float h=Rand(i+k*15)*.27f;
                    bank.Box(p+new Vector3(i*.89f,-11.53f-h,.41f),.97f,22,6.3f+Rand(i)*1.8f,Blood);
                    bank.Box(p+new Vector3(i*.89f,-.56f-h,.41f),.92f,.42f,6.16f, i%3==0?iron:Rust);
                }
                bank.Box(p+Vector3.down*.46f,7.43f,.41f,5.49f,iron);
                for(int j=-3;j<=3;j++)
                    bank.Box(p+new Vector3(j,-.22f,-2.28f),.65f,.056f,.57f,j%2==0?amber:Soot);
                var mast=p+new Vector3(-3*side,0,1.4f);
                bank.Box(mast+Vector3.up*2,.21f,5,.25f,iron);
                for(int i=0;i<3;i++)
                    bank.Box(mast+Vector3.up*(4.12f-i*.48f),.6f,.22f,.6f,i==1?amber:Frost);
                for(int j=0;j<5;j++)
                {
                    if(j!=2 && (j+2*k)%5==0) continue;
                    var q=p+new Vector3((-2+j)*side,-.03f-Rand(j+k)*.23f,2.23f+.48f*Rand(j+17*k));
                    bank.Box(q+Vector3.up*.39f,.94f,1.22f,.86f,j%2==0?iron:Soot);
                    bank.Box(q+Vector3.up*.87f,.79f,.065f,.89f,canvas);
                    bank.Box(q+Vector3.up*.37f,.22f,.82f,.91f,amber);
                    bank.Box(q+Vector3.back*.47f+Vector3.up*.59f,.26f,.25f,.08f,iron);
                    bank.Box(q+Vector3.back*.52f+Vector3.up*.59f,.14f,.045f,.04f,Soot);
                    for(int line=-1;line<=1;line+=2)
                        bank.Box(q+new Vector3(line*.357f,.37f,-.44f),.048f,1.18f,.071f,iron);
                    if(j<=k) bank.Box(q+Vector3.up*1.34f,.76f,.74f,.69f,iron);
                }
                // The stomach has grown over wreckage. Leave a different
                // piece of the expedition at each landing.
                for(int i=0;i<9;i++)
                {
                    var foot=p+new Vector3(-3.92f+i*.98f,-6-3*Rand(i+9*k),-3.59f);
                    var tip=p+new Vector3(-3.77f+i*.91f,-.68f+1.75f*Rand(i+k*29),-2.53f);
                    Spine(bank,foot,new Vector3(.65f*side,.6f,-.52f),tip,1.18f,Blood,Rust);
                }
                var wreck=p+new Vector3(3.4f*side,.35f,1.6f);
                void Scrap(int type,Vector3 offset,Vector3 angles)
                {
                    var chunk=art.Show(type.ToString(),this.root,wreck+offset);
                    chunk.localRotation=Quaternion.Euler(angles);
                }
                if(k==0 || k==3)
                {
                    Scrap(GarageDesigns.Wheel,Vector3.zero,new Vector3(0,18,58));
                    Scrap(GarageDesigns.Trim,new Vector3(-.81f,.56f,.81f),new Vector3(10,38,-39));
                    if(k==3) Scrap(GarageDesigns.Screw,Vector3.back*.89f,new Vector3(12,18,178));
                }
                else if(k==1)
                {
                    Scrap(GarageDesigns.Chair,Vector3.zero,new Vector3(40,127,-15));
                    Scrap(GarageDesigns.Jet,Vector3.right*.85f,new Vector3(12,54,83));
                }
                else
                {
                    Scrap(GarageDesigns.Locker,Vector3.zero,new Vector3(-5,25,-12));
                    Scrap(GarageDesigns.Locker,new Vector3(-.33f,.98f,.28f),new Vector3(-8,104,27));
                }
                for(int i=0;i<=k;i++)
                {
                    var ring=Vector3.up*(.68f+i*.38f)+mast;
                    bank.Box(ring,.26f,.15f,.3f,amber);
                }
                // Use actual articulated Diver meshes. Slumped against the
                // wreck with a detached helmet and an extinguished pack.
                var root=new GameObject("Lost traveller "+(k+1)).transform;
                root.SetParent(this.root,false);
                root.position=p+new Vector3(-1.6f*side,.054f,.81f);
                root.rotation=Quaternion.Euler(0,180+side*17*k,0);
                void Place(string key,Vector3 pivot,Vector3 target,Quaternion turn)
                {
                    var part=art.Show(key,root,target-turn*pivot);
                    part.localRotation=turn;
                }
                var hip=Vector3.up*.09f;
                var waist=Vector3.up*.89f;
                var bend=Quaternion.Euler(32+7*k,0,side*(31+4*k));
                foreach(string piece in new[]{"chest","pelvis","collar","strap-1","strap1"})
                    Place(piece,waist,hip,bend);
                Place("helmet",Vector3.up*1.65f,new Vector3(1.13f*side,.07f,.32f),Quaternion.Euler(53,15,67));
                foreach(int s in new[]{-1,1})
                {
                    var arm=new Vector3(.298f*s,1.342f,0);
                    var turn=Quaternion.Euler(-48,0,side*12+s*35);
                    foreach(string key in new[]{"arm","cap","sleeve","glove"})
                        Place(key+s,arm,hip+bend*(arm-waist),turn);
                    var leg=new Vector3(s*.119f,.893f,0);
                    foreach(string key in new[]{"thigh","shin","boot","knee"})
                        Place(key+s,leg,leg-waist+hip,Quaternion.Euler(-88,19*s+k*5,0));
                }
                var skull=root.TransformPoint(hip+bend*Vector3.up*.66f);
                var bone=Ink(0xd9be99);
                bank.Box(skull,.275f,.235f,.267f,bone);
                bank.Box(skull+Vector3.up*.124f,.21f,.042f,.19f,bone);
                bank.Box(skull-Vector3.up*.135f,.18f,.07f,.184f,bone);
                bank.Box(skull+new Vector3(0,-.052f,-.139f),.033f,.047f,.03f,Soot);
                for(int j=-1;j<=1;j+=2)
                {
                    bank.Box(skull+new Vector3(j*.068f,.015f,-.133f),.075f,.076f,.057f,Soot);
                    bank.Box(skull+new Vector3(j*.092f,-.041f,-.105f),.073f,.04f,.09f,bone);
                }
                for(int j=-2;j<=2;j++)
                    bank.Box(skull+new Vector3(j*.031f,-.115f,-.106f),.024f,.038f,.064f,bone);
            }
            Make(bank.Bake("The swallowed expedition"),Vector3.zero);
            for(int i=0;i<finds.Length;i++)
            {
                var m=new ReefMesh();
                var glow=i%3==0?Gold:i%3==1?Frost:Pore(0xff77bf);
                if(i%3==0)
                {
                    // Stamped tag in a dark tray with a bent retaining loop.
                    m.Box(Vector3.down*.16f,.57f,.19f,.56f,iron);
                    m.Box(Vector3.down*.06f,.55f,.035f,.51f,Soot);
                    m.Box(Vector3.zero,.29f,.099f,.46f,amber);
                    m.Box(Vector3.back*.24f,.29f,.099f,.043f,Gold);
                    for(int j=0;j<4;j++) m.Box(Vector3.forward*(j*.064f),.16f,.12f,.023f,Soot);
                }
                else if(i%3==1)
                {
                    // Ribbed wet-pack cell with an exposed charge column.
                    for(int j=0;j<3;j++)
                    {
                        var column=new Vector3(.15f*(j-1),.09f,.075f*Abs(j-1));
                        m.Box(column,.125f,.85f,.32f,iron);
                        m.Box(column,.086f,.57f,.35f,Frost);
                    }
                    for(int side=-1;side<=1;side+=2)
                        m.Box(Vector3.up*(.09f+side*.33f),.52f,.071f,.56f,amber);
                }
                else
                {
                    m.Box(Vector3.zero,.69f,.57f,.52f,Soot);
                    m.Box(Vector3.zero,.56f,.61f,.59f,iron);
                    for(int side=-1;side<=1;side+=2)
                    {
                        m.Box(new Vector3(side*.31f,0,0),.099f,.65f,.63f,amber);
                        m.Box(new Vector3(0,0,side*.32f),.41f,.12f,.04f,glow);
                    }
                    m.Box(Vector3.up*.31f,.47f,.087f,.41f,glow);
                }
                for(int j=0;j<=i%3;j++)
                    m.Box(Vector3.up*(.46f+.135f*j),.18f,.076f,.19f,glow);
                finds[i]=Make(m.Bake(Forge.Label(i)),Forge.Find(i));
            }
        }

        void AnimateForge(DriveSimulation s)
        {
            var maw=s.Maw;
            var lift=Vector3.up*(Forge.Lift*maw.Aperture);
            crown.localPosition=lift;
            mandible.localPosition=-lift;
            eyes.gameObject.SetActive(maw.Alert>.22f);
            eyes.localPosition=Vector3.up*(maw.Alert-1)*1.6f;
            for(int i=0;i<gills.Length;i++)
                gills[i].localPosition=Vector3.up*(Sounding.Breath(s.Tick)*(.54f+maw.Alert)*1.23f);
            for(int i=0;i<finds.Length;i++)
            {
                bool show=!maw.Owned(i);
                if(finds[i].gameObject.activeSelf!=show) finds[i].gameObject.SetActive(show);
                if(show) finds[i].position=Forge.Find(i)+Vector3.up*(.13f+.077f*Sin(s.Tick*.05f+i));
            }
        }

        void VentBubbles(float t,Vector3 eye,float strength)
        {
            for(int i=0;i<420;i++)
            {
                float age=Repeat(.37f*t+Rand(i+138),1);
                var p=vents[i%vents.Length];
                p+=new Vector3(Sin(i+t)*4,13+Rand(i+534)*15,Cos(i-t)*5)*age;
                float a=strength*InverseLerp(105,33,(eye-p).magnitude)*(1-age*age);
                float r=.05f+.24f*Rand(i+293);
                if(a>0) Glint(p,r,1.39f*r,new Color(1,.27f,.044f,a),1);
            }
        }
    }
}

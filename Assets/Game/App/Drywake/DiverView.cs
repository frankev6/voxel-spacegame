using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Pose each rigid piece of the original pressure suit around its actual drawing pivots.</summary>
    internal sealed class DiverView
    {
        readonly Transform root, pelvis, chest, helmet, scarf, pack;
        readonly Limb[] limbs = new Limb[2];
        readonly Valley world;
        readonly ModelLibrary art;
        internal Transform Pack => pack;
        float bend, lean, walk, swim;
        Transform Piece(string name,Transform parent) => art.Show(name,parent,Vector3.zero);

        internal DiverView(Valley valley,ModelLibrary library,Transform parent)
        {
            world=valley;
            art=library;
            root=new GameObject("Diver").transform;
            root.SetParent(parent,false);
            chest=Piece("chest",root);
            pelvis=Piece("pelvis",root);
            helmet=Piece("helmet",chest);
            scarf=Piece("scarf",chest);
            scarf.localScale=new Vector3(-.69f,.87f,.70f);
            pack=Piece("pack",chest);
            Piece("collar",chest);
            for (int i=0;i<2;i++) limbs[i]=new Limb(this,i*2-1);
        }

        static void Pivot(Transform model,Vector3 pivot,Vector3 place,Quaternion rotation)
        {
            model.localPosition=place-rotation*pivot;
            model.localRotation=rotation;
        }

        static Vector3 Joint(Vector3 a,Vector3 b,Vector3 pole,float upper,float lower)
        {
            var delta=b-a;
            float d=Mathf.Max(.001f,delta.magnitude);
            float along=(d*d+upper*upper-lower*lower)/(2*d);
            float height=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            return a+delta*(along/d)+Vector3.ProjectOnPlane(pole,delta).normalized*height;
        }

        sealed class Limb
        {
            internal readonly int Side;
            internal readonly Transform Thigh, Shin, Boot, Arm, Sleeve, Glove, Cap;
            internal readonly Vector3 Hip, Knee, Foot, Shoulder, Elbow, Hand;
            internal Limb(DiverView suit,int s)
            {
                Side=s;
                Hip=new Vector3(.119f*s,.893f,0);
                Knee=new Vector3(.141f*s,.546f,.105f-s*.118f);
                Foot=new Vector3(.173f*s,.153f,-s*.155f);
                Shoulder=new Vector3(.298f*s,1.342f,0);
                Elbow=new Vector3(.351f*s,1.053f,-.02f);
                Hand=new Vector3(.405f*s,.854f,.137f);
                Transform Make(string key)=>suit.Piece(key+s,suit.root);
                Thigh=Make("thigh"); Shin=Make("shin"); Boot=Make("boot");
                suit.Piece("knee"+s,Shin);
                Arm=Make("arm"); Sleeve=Make("sleeve"); Glove=Make("glove"); Cap=Make("cap");
                suit.Piece("strap"+s,suit.chest);
            }
        }

        internal void Present(bool first,bool build,float dt,float pitch,float yaw,float alpha)
        {
            var sim = world.Sim;
            var ride = sim.Active;
            bool seated = ride!=null;
            bool bike = seated && GarageDesigns.Saddle(sim.Seat);
            var body = sim.Diver;
            float t=1-Mathf.Exp(-14*dt);
            float speed = Vector3.ProjectOnPlane(body.Velocity,Vector3.up).magnitude;
            // Air still tugs the scarf while both boots are planted on a moving deck.
            float pace = sim.OnDeck ? Vector3.ProjectOnPlane(
                body.Velocity-sim.StandingVelocity,Vector3.up).magnitude : speed;
            walk = Mathf.Lerp(walk,!seated && sim.DiverGrounded ? Mathf.Clamp01(pace/4) : 0,t);
            bend = Mathf.Lerp(bend,sim.Brace,t);
            float phase=sim.Stride;
            float stride=walk*Mathf.Sin(phase);
            float bob=Mathf.Abs(stride)*.058f - bend*.205f;
            var origin = new Vector3(0,.893f,0);
            var local = seated ? GarageDesigns.Seat(sim.Seat) : Vector3.zero;
            var orient = seated ? GarageDesigns.Orientation(sim.Seat) : Quaternion.identity;
            var rotation=seated ? ride.Root.rotation*orient : body.RenderRotation(alpha);
            var position=seated ? ride.Root.TransformPoint(local)-rotation*origin : body.RenderPosition(alpha);
            swim=Mathf.Lerp(swim,sim.Swimming && !first ? Mathf.Lerp(14,62,Mathf.Clamp01(speed/4)):0,t);
            if (!first && sim.Swimming)
            {
                var pivot=position+rotation*origin;
                rotation*=Quaternion.Euler(swim,0,0);
                position=pivot-rotation*origin;
            }
            root.SetPositionAndRotation(position,rotation);
            float rest=seated || !sim.DiverGrounded ? 0 : (1-walk)*(1-bend);
            float breath=.006f*Mathf.Sin(sim.Tick*.045f)*rest;
            var pelvisAt=origin+Vector3.up*(seated?0:bob-.035f+.038f*rest+breath);
            lean=Mathf.Lerp(lean,seated ? (bike?26:5) : sim.Swimming ? 0 : sim.Flying?24:walk*10+bend*18,t);
            float steer=sim.Driver ? ride.Motion.Steer : 0;
            var twist=Quaternion.Euler(lean, -stride*8+steer*8, -steer*6-stride*3);
            Pivot(chest,origin,pelvisAt,twist);
            Pivot(pelvis,origin,pelvisAt,Quaternion.Euler(0,stride*9,0));
            var neck=Vector3.up*1.45f;
            Pivot(helmet,neck,neck,Quaternion.Euler(pitch*.52f-lean*.65f-swim*.82f,seated?Mathf.Clamp(yaw,-54,54):0,0));
            var wind=world.Rocks.Wind(position,sim.Tick/60f);
            // Both tails share one authored knot. Pin it inside the collar and
            // sweep the free ends past the outer edge of the pack.
            var knot=Vector3.Scale(scarf.localScale,new Vector3(-.16f,1.45f,0));
            float sweep=Mathf.Clamp(Mathf.Lerp(-42,-36,Mathf.Clamp01(speed/9))+wind.x*.45f,-47,-34);
            Pivot(scarf,knot,new Vector3(.175f,1.418f,.058f),
                Quaternion.Euler(4+Mathf.Min(speed,26)+Mathf.Sin(sim.Tick*.19f)*wind.magnitude,sweep,0));
            scarf.gameObject.SetActive(!seated || bike);
            pack.gameObject.SetActive(!seated || bike);
            chest.gameObject.SetActive(!first);
            pelvis.gameObject.SetActive(!first);
            foreach (var limb in limbs)
            {
                int s=limb.Side;
                float lift=Mathf.Max(0,Mathf.Cos(phase)*s)*walk;
                var hip=pelvisAt+limb.Hip-origin;
                var foot=new Vector3(s*.16f,.153f+lift*.165f, s*stride*.294f-s*.105f*(1-walk));
                if (seated) foot=bike ? new Vector3(s*.295f,.37f,-.105f) : new Vector3(.175f*s,.49f,.472f);
                else if(sim.Swimming) foot=new Vector3(.16f*s,.14f+.07f*Mathf.Cos(phase),-.15f+.21f*s*Mathf.Sin(phase));
                else if (!sim.DiverGrounded)
                    foot = new Vector3(s*.235f,.309f+.092f*s,sim.Flying?-.37f:.21f*s);
                else
                {
                    var probe = root.TransformPoint(foot)+Vector3.up*.39f;
                    if (world.Floor(probe,.84f,out var floor,out _))
                        foot.y+=Mathf.Clamp(floor.Point.y-position.y,-.14f,.24f);
                }
                // Relax into the authored, staggered stance when both boots
                // are on the floor. Keep the knee solver on steps and landings.
                float flat=rest*(1-Mathf.Clamp01(Mathf.Abs(foot.y-.153f)*8));
                foot=Vector3.Lerp(foot,limb.Foot,flat);
                var knee=Vector3.Lerp(Joint(hip,foot,new Vector3(s*.22f,0,1),.383f,.421f),limb.Knee,flat);
                Pivot(limb.Thigh,limb.Hip,hip,Quaternion.FromToRotation(limb.Knee-limb.Hip,knee-hip));
                Pivot(limb.Shin,limb.Knee,knee,Quaternion.FromToRotation(limb.Foot-limb.Knee,foot-knee));
                Pivot(limb.Boot,limb.Foot,foot,Quaternion.Euler(lift*24+(sim.Flying?32:0),0,0));
                var shoulder=pelvisAt+twist*(limb.Shoulder-origin);
                Vector3 hand=new Vector3(.398f*s,.889f+bob,.095f-stride*.27f*s);
                if (sim.Driver)
                {
                    var controls=Quaternion.Inverse(orient)*(GarageDesigns.Controls(sim.Seat)-local);
                    hand=origin+controls+GarageView.SteeringRotation(sim.Seat,steer)*
                        new Vector3((bike?.39f:.19f)*s,0,0);
                }
                else if (seated)
                    hand=knee+new Vector3(.02f*s,.132f,-.085f);
                else if(sim.Swimming && !first)
                    hand=shoulder+new Vector3(s*(.21f+.12f*Mathf.Sin(phase)),.19f+.28f*Mathf.Cos(phase),.23f-.13f*Mathf.Sin(phase));
                else if (sim.Flying || !sim.DiverGrounded)
                    hand=new Vector3(s*.54f,1.11f,.34f);
                else if (build || first)
                    hand = new Vector3(.225f*s,1.203f+.06f*stride,.462f);
                float relaxed=first || build ? 0 : rest;
                hand=Vector3.Lerp(hand,limb.Hand+Vector3.up*breath,relaxed);
                var elbow=Vector3.Lerp(Joint(shoulder,hand,new Vector3(.35f*s,-1,-.8f),.301f,.27f),
                    limb.Elbow+Vector3.up*breath,relaxed);
                Pivot(limb.Arm,limb.Shoulder,shoulder,Quaternion.FromToRotation(limb.Elbow-limb.Shoulder,elbow-shoulder));
                Pivot(limb.Cap,limb.Shoulder,shoulder,twist);
                var sleeve=Quaternion.FromToRotation(limb.Hand-limb.Elbow,hand-elbow);
                Pivot(limb.Sleeve,limb.Elbow,elbow,sleeve);
                Pivot(limb.Glove,limb.Hand,hand,sleeve);
                limb.Thigh.gameObject.SetActive(!first);
                limb.Shin.gameObject.SetActive(!first);
                limb.Boot.gameObject.SetActive(!first);
                limb.Cap.gameObject.SetActive(!first);
                limb.Arm.gameObject.SetActive(!first);
            }
        }
    }
}

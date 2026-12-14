using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // These are visual joints in the imported shop, never collision or simulation
    // state. Use the Diver's head for attention. Only the nacre follows the camera.
    internal sealed class MolterRig
    {
        readonly Transform shop, mantle, throat, face, shoulder, arm, wrist, seed;
        readonly Transform blueShoulder, elbow, palm, sorter, hand, cord, ferrule;
        readonly Transform[] gills=new Transform[6], ribs=new Transform[5];
        readonly Transform[] curls=new Transform[10], lures=new Transform[2];
        readonly Quaternion[] roots=new Quaternion[10], stalks=new Quaternion[2];
        readonly Vector3 maskBase, collarBase, cordSpan;
        readonly Transform[] eyes=new Transform[8], pupils=new Transform[8], fans=new Transform[8];
        readonly Transform[] petals=new Transform[6];
        readonly Vector3[] centres=new Vector3[8];
        readonly Quaternion[] hinges=new Quaternion[8], buds=new Quaternion[6];
        readonly MeshRenderer cave;
        readonly MaterialPropertyBlock light=new MaterialPropertyBlock(), trail=new MaterialPropertyBlock();
        readonly List<MeshRenderer> shell=new List<MeshRenderer>(32);
        Vector2 gaze, turn;
        double lastTick;
        float age, interest, offerAge, clock;
        bool watching, offering, lit, still=true, nearby;

        internal MolterRig(Transform root)
        {
            shop=root;
            mantle=root.Find("mantle");
            throat=mantle.Find("throat");
            collarBase=throat.localPosition;
            face=mantle.Find("face");
            maskBase=face.localPosition;
            shoulder=mantle.Find("amberShoulder");
            arm=shoulder.Find("offer");
            wrist=arm.Find("wrist");
            seed=wrist.Find("seed");
            blueShoulder=mantle.Find("blueShoulder");
            elbow=blueShoulder.Find("blueElbow");
            palm=elbow.Find("blueWrist");
            sorter=mantle.Find("sorter");
            hand=sorter.Find("hand");
            ferrule=palm.Find("ferrule");
            cord=face.Find("cord");
            cordSpan=cord.Find("tap").localPosition;

            void Surface(Transform joint) => shell.Add(joint.GetComponent<MeshRenderer>());
            cave=root.GetComponent<MeshRenderer>();
            Surface(mantle);
            Surface(face);
            Surface(shoulder);
            Surface(arm);
            Surface(wrist);
            Surface(blueShoulder);
            Surface(elbow);
            Surface(palm);
            Surface(sorter);
            Surface(hand);
            for (int i=0;i<ribs.Length;i++) Surface(ribs[i]=mantle.Find("rib"+i));
            for (int i=0;i<gills.Length;i++) Surface(gills[i]=mantle.Find("gill"+i));
            for (int i=0;i<curls.Length;i++)
            {
                curls[i]=face.Find("feeler"+i);
                roots[i]=curls[i].localRotation;
            }
            for (int i=0;i<lures.Length;i++)
            {
                lures[i]=face.Find("lure"+i);
                stalks[i]=lures[i].localRotation;
            }
            for (int i=0;i<eyes.Length;i++)
            {
                eyes[i]=face.Find("eye"+i);
                pupils[i]=eyes[i].Find("pupil"+i);
                centres[i]=pupils[i].localPosition;
                fans[i]=face.Find("fan"+i);
                hinges[i]=fans[i].localRotation;
                Surface(fans[i]);
            }
            for (int i=0;i<petals.Length;i++)
            {
                petals[i]=seed.Find("petal"+i);
                buds[i]=petals[i].localRotation;
            }
            var p=shop.position;
            light.SetVector("_ShellOrigin",new Vector4(p.x,p.y,p.z,1/shop.lossyScale.x));
            foreach (var surface in shell) surface.SetPropertyBlock(light);
            trail.SetVector("_ShellOrigin",light.GetVector("_ShellOrigin"));
            trail.SetVector("_CaveVisitor",new Vector4(0,0,120,1));
            cave.SetPropertyBlock(trail);
        }

        void SetLight(float wave,float bloom)
        {
            // Feed the whole shell one wave, regardless of which joint owns
            // a plate. The seed lights only the merchant and his counter.
            if (!lit && wave==0 && bloom==0) return;
            lit=wave>0 || bloom>0;
            var p=seed.TransformPoint(Vector3.down*.205f);
            light.SetFloat("_ShellWave",wave);
            var seedLight=new Vector4(p.x,p.y,p.z,bloom);
            light.SetVector("_OpenSeed",seedLight);
            trail.SetFloat("_ShellWave",wave);
            trail.SetVector("_OpenSeed",seedLight);
            foreach (var surface in shell) surface.SetPropertyBlock(light);
        }

        internal void Present(DriveSimulation sim,float blend)
        {
            double tick=(double)sim.Tick+blend;
            float delta=Min(.1f,Max(0,(float)(tick-lastTick)*DriveSimulation.TickDelta));
            lastTick=tick;
            UpdatePose(sim.Diver.Position+Vector3.up*(sim.OnFoot?1.62f:1.05f),delta);
        }

        static float Ramp(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));

        internal void UpdatePose(Vector3 visitor,float dt)
        {
            Vector3 fromShop=visitor-shop.position;
            float range=fromShop.sqrMagnitude;
            // Respiration continues before he notices us and after we leave.
            // Ease to the cast pose well before culling distant animation.
            float wake=1-Ramp(48*48,72*72,range);
            // The first shell is outside the animal's animation radius. The
            // trail is in metres along the market lane, independent of gaze.
            if (range>100*100 && !nearby && !watching && interest==0 && still) return;
            nearby=range<=100*100;
            var lane=shop.InverseTransformDirection(fromShop);
            float width=15+10*(1-Ramp(16,37,lane.z));
            float inside=(1-Ramp(width-3,width+1,Abs(lane.x)))*
                (1-Ramp(width+1,width+6,lane.y))*Ramp(-17,-10,lane.z)*(1-Ramp(82,91,lane.z));
            trail.SetVector("_CaveVisitor",new Vector4(lane.x,lane.y,lane.z,1+inside));
            if (wake==0 && !watching && interest==0 && still)
            {
                cave.SetPropertyBlock(trail);
                return;
            }
            still=wake==0;
            clock+=dt;
            // The exit radius is wider so standing on the threshold cannot
            // restart the greeting. Finish settling before another entrance.
            var centre=shop.TransformPoint(mantle.localPosition+maskBase);
            var d=shop.InverseTransformDirection(visitor-centre);
            if (watching && (range>29*29 || d.z<-.5f)) watching=false;
            if (!watching && interest==0 && d.z>=1 && range<=24*24)
            {
                watching=true;
                age=offerAge=0;
                offering=false;
            }
            if (watching || interest>0) age+=dt;
            interest=MoveTowards(interest,watching?1:0,dt*(watching?3.5f:1.6f));
            float yaw=Atan2(d.x,Max(1,d.z))*Rad2Deg;
            // The cast already bows about 20 degrees towards a standing customer.
            float pitch=Atan2(-d.y,Max(1,new Vector2(d.x,d.z).magnitude))*Rad2Deg-20;
            var aim=new Vector2(Clamp(yaw,-42,42),Clamp(pitch,-34,34));
            gaze=Vector2.Lerp(gaze,aim,1-Exp(-18*dt));
            turn=Vector2.Lerp(turn,aim,1-Exp(-4.2f*dt));
            if (age>=1.85f && range<18*18 && watching && !offering)
            {
                offering=true;
                offerAge=0;
            }
            if (offering && interest>0)
            {
                offerAge+=dt;
                if (offerAge>=12) offering=false;
            }

            float nod=Ramp(.12f,.43f,age)-Ramp(.43f,.96f,age);
            float listen=Ramp(.4f,1.2f,age)-Ramp(1.45f,2.5f,age);
            float lift=Ramp(.22f,1.27f,offerAge)-Ramp(3.73f,5.05f,offerAge);
            float bloom=Ramp(1.18f,1.83f,offerAge)-Ramp(3.45f,4.16f,offerAge);
            float breath=Sin(1.69f*clock+.19f*Sin(.81f*clock));
            float lean=turn.x*interest;
            float search=Sin(1.12f*clock);
            float sway=wake*(.94f*search+.43f*Sin(2.23f*clock));
            // The heavy trunk follows first. Nothing in the shop inherits it.
            mantle.localRotation=Quaternion.Euler(1.42f*breath*wake,.074f*lean+.62f*sway,
                -.63f*sway-.74f*lift*interest);
            Breathe(wake,lean);

            // A rotating mask alone drove the far temple into the shell.
            // Extend the neck under the trailing edge and let the eyes finish
            // the look. Use the same rest pose every frame, including on exit.
            float tilt=Clamp(.34f*turn.y+6*nod-3*listen+1.2f*breath,-13,13)*interest;
            float swivel=.355f*lean;
            float roll=Clamp(6*listen-.074f*turn.x-2.5f*lift,-6,6)*interest;
            float extension=.015f*Abs(swivel)+.01f*Abs(tilt);
            var reachHead=new Vector3(.003f*lean,.046f*breath*wake+.054f*interest*listen,
                extension+.041f*wake*(1+Sin(1.69f*clock-.43f)));
            face.localPosition=maskBase+reachHead;
            face.localRotation=Quaternion.Euler(tilt,swivel,roll);
            throat.localPosition=collarBase+reachHead*.4f;
            throat.localRotation=Quaternion.Euler(.32f*tilt,.29f*swivel,.4f*roll);
            throat.localScale=new Vector3(1,1,1+.48f*extension);
            Feelers(wake,tilt,swivel);

            float x=Clamp((gaze.x-.31f*turn.x)/29,-1,1);
            float y=Clamp((gaze.y-.36f*turn.y)/23,-1,1);
            for (int i=0;i<eyes.Length;i++)
            {
                int pair=i/2;
                float side=i%2==0?-1:1;
                // Fold across the face in pairs, then flare, from inside out.
                float t=age-.105f*pair;
                float flare=Ramp(.14f,.56f,t)-Ramp(.66f,1.54f,t);
                float tuck=Ramp(0,.14f,t)-Ramp(.14f,.38f,t);
                float tip=interest*(flare*22-tuck*6+5*bloom)+wake*3*Sin(clock*1.69f-.34f*pair);
                fans[i].localRotation=hinges[i]*Quaternion.Euler(tip*.72f,0,-side*tip*.65f);

                // Pupils run ahead of the heavier mask and settle within the
                // curved cups. Their local Z is the original radius of each eye.
                var rest=centres[i];
                pupils[i].localPosition=rest+rest.z*interest*new Vector3(.54f*x,-.23f*y,-.024f*x*x);
                float blink=Max(0,1-Abs(Repeat(t+.82f,4.76f)-1.14f)/.135f);
                float resting=Max(0,1-Abs(Repeat(clock-.085f*pair,6.82f)-5.8f)/.17f);
                blink=Lerp(resting,blink,interest);
                eyes[i].localScale=new Vector3(1,1-.91f*wake*SmoothStep(0,1,blink),1);
            }
            // Unfold forward before lifting. Give the crest extra room when
            // he turns towards this shoulder, then draw back below the fan.
            float wind=Ramp(0,.22f,offerAge)-Ramp(.22f,.53f,offerAge);
            float reach=interest*(lift-.108f*wind);
            float unfold=interest*(Ramp(.07f,.86f,offerAge)-Ramp(4.04f,5.14f,offerAge));
            float clearance=Max(0,lean)/42;
            shoulder.localRotation=Quaternion.Euler(1.8f*breath*wake-13*reach,
                2*sway-10*unfold+(10-7*unfold)*clearance,-1.4f*sway+2*reach);
            arm.localRotation=Quaternion.Euler(-5*reach,(48+turn.x*.07f)*unfold+2.1f*sway,
                -7*reach+2.5f*wake*Sin(1.69f*clock-.49f));
            wrist.localRotation=Quaternion.Euler(18*reach+3*sway,-6*unfold,2*reach-3*sway);
            seed.localRotation=Quaternion.Euler(-7*reach,interest*(73*bloom+9*lift*breath),8*reach);
            for (int i=0;i<petals.Length;i++)
            {
                float t=offerAge-.055f*i;
                float open=Ramp(1.07f,1.57f,t)-Ramp(3.32f,3.93f,t);
                petals[i].localRotation=buds[i]*Quaternion.Euler(-interest*open*(43+5*Sin(5*t)),0,0);
            }
            TendSeeds(wake,sway,breath,clearance);
            float wave=age<2.1f && watching ? age*2.58f : 0;
            SetLight(wave,interest*bloom*(.91f+.09f*Sin(9*offerAge)));
            cave.SetPropertyBlock(trail);
            if (interest==0) gaze=turn=Vector2.zero;
        }

        void Breathe(float wake,float lean)
        {
            // A breath propagates from the lower ribs to the small gills.
            // Fold the high edges under the mask as it turns to that side.
            float tuck=Max(0,lean)/42;
            for (int i=0;i<ribs.Length;i++)
            {
                float swing=wake*(1.6f+2.4f*Sin(1.69f*clock-.41f*i));
                ribs[i].localRotation=Quaternion.Euler(-.62f*swing,.84f*swing-1.4f*tuck*i,-.35f*swing);
            }
            for (int i=0;i<gills.Length;i++)
            {
                float beat=1.69f*clock-.38f*i-1.11f;
                float flare=wake*(2+3.9f*Sin(beat)+1.17f*Sin(beat*2));
                gills[i].localRotation=Quaternion.Euler(.32f*flare,flare-2.8f*i*tuck,-.58f*flare);
            }
        }

        void Feelers(float wake,float tilt,float swivel)
        {
            // The long coral tips lag the turn. Their roots stay in the chin.
            float trail=interest*(gaze.x-turn.x);
            for (int i=0;i<curls.Length;i++)
            {
                float side=i%2==0?-1:1;
                float phase=2.13f*clock-i*.51f;
                float sweep=6.8f*Sin(phase)+2.4f*Sin(.56f*phase+side);
                curls[i].localRotation=roots[i]*Quaternion.Euler(
                    -.42f*tilt+wake*(sweep*.54f-5),-.5f*swivel,
                    side*wake*sweep-.33f*trail);
            }
            for (int i=0;i<lures.Length;i++)
            {
                float tick=clock*2.41f+i*1.55f;
                // Lift the long side clear of the sorting hand on a deep bow.
                float lift=i==1?.89f*Max(0,tilt):0;
                lures[i].localRotation=stalks[i]*Quaternion.Euler(
                    -.46f*tilt-lift+wake*(5*Cos(tick)-4),-.54f*swivel,
                    9*wake*Sin(tick)-.41f*trail);
            }
        }

        void TendSeeds(float wake,float sway,float breath,float clearance)
        {
            // While the presenting arm settles, the other wrist rolls the
            // blue seed forward. The little hand feels along the counter.
            float inspect=interest*(Ramp(5.08f,6.09f,offerAge)-Ramp(7.1f,8.44f,offerAge));
            float shift=Sin(1.63f*clock+.67f)*wake;
            blueShoulder.localRotation=Quaternion.Euler(-1.4f*shift,-1.9f*sway+2*inspect,1.58f*shift);
            elbow.localRotation=Quaternion.Euler(3*shift,-2.8f*sway-9*inspect,
                2.16f*wake*breath+2*inspect);
            palm.localRotation=Quaternion.Euler(-9*inspect+4*sway,3*shift-13*inspect,
                -10*inspect+5*wake*Sin(2.17f*clock));
            float check=Repeat(clock,5.31f);
            float tap=wake*(Ramp(1.37f,1.83f,check)-Ramp(2.32f,3.01f,check));
            sorter.localRotation=Quaternion.Euler(3*shift,2.77f*sway+6*interest+13*clearance,3*shift+4*tap);
            hand.localRotation=Quaternion.Euler(-7*tap-4*sway,5*shift+15*tap,
                -17*tap-4.5f*wake*Sin(2.81f*clock));

            // Both ends move. Rotate and stretch the curved hose between its
            // sockets rather than leaving either fitting behind as the head lifts.
            var span=face.InverseTransformPoint(ferrule.position)-cord.localPosition;
            cord.localRotation=Quaternion.FromToRotation(cordSpan,span);
            cord.localScale=Vector3.one*(span.magnitude/cordSpan.magnitude);
        }
    }
}

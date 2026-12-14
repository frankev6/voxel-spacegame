using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // These are visual joints in the imported shop, never collision or simulation
    // state. Use the Diver's head for attention. Only the nacre follows the camera.
    internal sealed class MolterRig
    {
        readonly Transform shop, face, arm, wrist, seed;
        readonly Transform[] eyes=new Transform[8], pupils=new Transform[8], fans=new Transform[8];
        readonly Transform[] petals=new Transform[6];
        readonly Vector3[] centres=new Vector3[8];
        readonly Quaternion[] hinges=new Quaternion[8], buds=new Quaternion[6];
        readonly MaterialPropertyBlock light=new MaterialPropertyBlock();
        readonly MeshRenderer[] shell=new MeshRenderer[12];
        Vector2 gaze, turn;
        double lastTick;
        float age, interest, offerAge;
        bool watching, offering, lit;

        internal MolterRig(Transform root)
        {
            shop=root;
            face=root.Find("face");
            arm=root.Find("offer");
            wrist=arm.Find("wrist");
            seed=wrist.Find("seed");
            shell[0]=shop.GetComponent<MeshRenderer>();
            shell[1]=face.GetComponent<MeshRenderer>();
            shell[2]=arm.GetComponent<MeshRenderer>();
            shell[3]=wrist.GetComponent<MeshRenderer>();
            for (int i=0;i<eyes.Length;i++)
            {
                eyes[i]=face.Find("eye"+i);
                pupils[i]=eyes[i].Find("pupil"+i);
                centres[i]=pupils[i].localPosition;
                fans[i]=face.Find("fan"+i);
                hinges[i]=fans[i].localRotation;
                shell[i+4]=fans[i].GetComponent<MeshRenderer>();
            }
            for (int i=0;i<petals.Length;i++)
            {
                petals[i]=seed.Find("petal"+i);
                buds[i]=petals[i].localRotation;
            }
            var p=shop.position;
            light.SetVector("_ShellOrigin",new Vector4(p.x,p.y,p.z,1/shop.lossyScale.x));
            foreach (var surface in shell) surface.SetPropertyBlock(light);
        }

        void SetLight(float wave,float bloom)
        {
            // Feed the whole shell one wave, regardless of which joint owns
            // a plate. The seed lights only the merchant and his counter.
            if (!lit && wave==0 && bloom==0) return;
            lit=wave>0 || bloom>0;
            var p=seed.TransformPoint(Vector3.down*.205f);
            light.SetFloat("_ShellWave",wave);
            light.SetVector("_OpenSeed",new Vector4(p.x,p.y,p.z,bloom));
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
            if (!watching && interest==0 && range>24*24) return;
            // The exit radius is wider so standing on the threshold cannot
            // restart the greeting. Finish settling before another entrance.
            var d=shop.InverseTransformDirection(visitor-face.position);
            if (watching && (range>29*29 || d.z<-.5f)) watching=false;
            if (!watching && interest==0)
            {
                if (d.z<1 || range>24*24) return;
                watching=true;
                age=offerAge=0;
                offering=false;
            }
            age+=dt;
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
            if (offering)
            {
                offerAge+=dt;
                if (offerAge>=12) offering=false;
            }

            float nod=Ramp(.12f,.43f,age)-Ramp(.43f,.96f,age);
            float listen=Ramp(.4f,1.2f,age)-Ramp(1.45f,2.5f,age);
            float lift=Ramp(.22f,1.27f,offerAge)-Ramp(3.73f,5.05f,offerAge);
            float bloom=Ramp(1.18f,1.83f,offerAge)-Ramp(3.45f,4.16f,offerAge);
            float breath=Sin(2.55f*age);
            face.localRotation=Quaternion.Euler(interest*new Vector3(
                .51f*turn.y+8*nod-4*listen+1.25f*breath,
                .48f*turn.x,7*listen-.105f*turn.x-3*lift));

            float x=Clamp((gaze.x-.36f*turn.x)/29,-1,1);
            float y=Clamp((gaze.y-.36f*turn.y)/23,-1,1);
            for (int i=0;i<eyes.Length;i++)
            {
                int pair=i/2;
                float side=i%2==0?-1:1;
                // Fold across the face in pairs, then flare, from inside out.
                float t=age-.105f*pair;
                float flare=Ramp(.14f,.56f,t)-Ramp(.66f,1.54f,t);
                float tuck=Ramp(0,.14f,t)-Ramp(.14f,.38f,t);
                float tip=interest*(flare*22-tuck*8+5*bloom+2*Sin(t*2.55f));
                fans[i].localRotation=hinges[i]*Quaternion.Euler(tip*.72f,0,-side*tip*.65f);

                // Pupils run ahead of the heavier mask and settle within the
                // curved cups. Their local Z is the original radius of each eye.
                var rest=centres[i];
                pupils[i].localPosition=rest+rest.z*interest*new Vector3(.54f*x,-.23f*y,-.024f*x*x);
                float blink=Max(0,1-Abs(Repeat(t+.82f,4.76f)-1.14f)/.135f);
                eyes[i].localScale=new Vector3(1,1-.91f*interest*SmoothStep(0,1,blink),1);
            }
            // A short draw back precedes the reach. Counter-rotate at the
            // wrist so the brass lock hangs down as the seed unfurls.
            float wind=Ramp(0,.22f,offerAge)-Ramp(.22f,.53f,offerAge);
            float reach=interest*(lift-.108f*wind);
            arm.localRotation=Quaternion.Euler(-5*reach,(15+turn.x*.11f)*reach,-28*reach);
            wrist.localRotation=Quaternion.Euler(10*reach,9*reach,20*reach);
            seed.localRotation=Quaternion.Euler(-7*reach,interest*(73*bloom+9*lift*breath),8*reach);
            for (int i=0;i<petals.Length;i++)
            {
                float t=offerAge-.055f*i;
                float open=Ramp(1.07f,1.57f,t)-Ramp(3.32f,3.93f,t);
                petals[i].localRotation=buds[i]*Quaternion.Euler(-interest*open*(43+5*Sin(5*t)),0,0);
            }
            float wave=age<2.1f && watching ? age*2.58f : 0;
            SetLight(wave,interest*bloom*(.91f+.09f*Sin(9*offerAge)));
            if (interest==0) gaze=turn=Vector2.zero;
        }
    }
}

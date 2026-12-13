using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // Only scalar envelopes cross from the simulation. The oscillator clocks
    // run at the native audio rate, independent of presentation frame rate.
    internal sealed class LakeSound
    {
        volatile float water,throat,alarm,stream;
        float wet,dark,cry,wash,muffled,hiss,tide,song,beat,pulse,bubble,drone;
        internal void Follow(DriveSimulation s,bool muted)
        {
            Vector3 head=s.Diver.Position+Vector3.up*(s.OnFoot?1.54f:.7f);
            water=muted||!Sounding.Inside(head)?0:InverseLerp(.18f,-.36f,head.y);
            throat=water*s.Dread;
            alarm=throat*InverseLerp(1.4f,2.6f,s.WakePhase)*InverseLerp(8,3,s.WakePhase);
            stream=water*Clamp01(.35f*Sounding.Flow(head,s.Tick).magnitude+.09f*s.Diver.Velocity.magnitude);
        }

        static float Cycle(ref float phase,float hz,float dt)
        {
            phase+=hz*dt;
            if(phase>=1) phase-=1;
            return 6.283185f*phase;
        }

        internal float Mix(float dry,float noise,float dt)
        {
            if(wet+water<.0001f) return dry;
            wet+=(water-wet)*dt*10;
            dark+=(throat-dark)*dt*3;
            cry+=(alarm-cry)*dt*5;
            wash+=(stream-wash)*dt*7;
            muffled+=(dry-muffled)*dt*1600;
            hiss+=(noise-hiss)*dt*420;
            float breath=Sin(Cycle(ref tide,.217f,dt));
            float low=Cycle(ref drone,43+breath*.45f-dark*11,dt);
            float call=Cycle(ref song,185+35*breath+Sin(low)*.27f-cry*96,dt);
            float throb=Cycle(ref beat,.57f+cry*.35f,dt);
            float doublet=Pow(Max(0,Cos(throb)),26)+.54f*Pow(Max(0,Cos(throb-1)),36);
            Cycle(ref pulse,4.73f+breath*1.8f,dt);
            float pop=Sin(Cycle(ref bubble,480+920*pulse+breath*130,dt))*Pow(1-pulse,10);
            float swell=.026f*(1+breath)*Sin(call)+.018f*Sin(low);
            float voice=Sin(low*2)+.4f*Sin(low*3+Sin(call))+.7f*Sin(low);
            return Lerp(dry,.49f*muffled+swell+hiss*(.34f+.84f*wash)+pop*(.025f+.115f*wash),wet)
                +dark*(.039f+.085f*doublet)*voice+cry*(.11f*Sin(call)+.062f*Sin(2*call+low)+.18f*hiss);
        }
    }
}

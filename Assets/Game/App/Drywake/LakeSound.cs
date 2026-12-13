using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // Only scalar envelopes cross from the simulation. The oscillator clocks
    // run at the native audio rate, independent of presentation frame rate.
    internal sealed class LakeSound
    {
        volatile float water,throat,alarm,stream,lung,closing,within;
        float clench,inside,creak;
        float wet,dark,cry,wash,muffled,hiss,tide,song,beat,pulse,bubble,drone,breathing,rumble,cavern;
        internal void Follow(DriveSimulation s,bool muted)
        {
            Vector3 head=s.Diver.Position+Vector3.up*(s.OnFoot?1.54f:.7f);
            water=muted||!Sounding.Inside(head)?0:InverseLerp(.18f,-.36f,head.y);
            throat=water*s.Dread;
            lung=Sounding.Breath(s.Tick);
            within=Forge.Within(head)?water:0;
            closing=s.Maw.Swallowed && !s.Maw.Returning ? 1-s.Maw.Aperture:0;
            alarm=throat*InverseLerp(1.4f,2.6f,s.WakePhase)*InverseLerp(8,3,s.WakePhase);
            bool jet=s.OnFoot?s.PackFlow.sqrMagnitude>0:s.Active.Motion.Water.Jetting || s.Active.Motion.Boosting;
            stream=water*Clamp01(.29f*Sounding.Flow(head,s.Tick).magnitude+.032f*s.Diver.Velocity.magnitude+(jet?.6f:0));
        }

        static float Cycle(ref float phase,float hz,float dt)
        {
            phase+=hz*dt;
            if(phase>=1) phase-=1;
            return 6.283185f*phase;
        }

        internal float Mix(float dry,float noise,float dt)
        {
            if(wet+water<.0001f)
            {
                wet=dark=cry=wash=muffled=hiss=clench=inside=0;
                return dry;
            }
            inside+=(within-inside)*dt*3;
            clench+=(closing-clench)*dt*7;
            float slam=Max(0,closing-clench)*7;
            breathing+=(lung-breathing)*dt*11;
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
            // The fundamental is felt at the floor. Its second and third
            // harmonics keep the creature audible on smaller speakers.
            float blow=breathing*breathing*breathing;
            float bass=Cycle(ref rumble,37.5f-4.8f*blow+1.1f*breath,dt);
            float sub=Cycle(ref cavern,49-7*blow,dt);
            float voice=Sin(bass)+.58f*Sin(2*bass+Sin(sub)*.45f)+.31f*Sin(3*bass)+.42f*Sin(sub);
            float grind=Sin(Cycle(ref creak,86-34*clench+3*breath,dt));
            float gut=inside*(.063f*doublet*Sin(sub)+.028f*grind*blow+slam*(.15f*grind+.38f*hiss));
            return Lerp(dry,.49f*muffled+swell+hiss*(.34f+.84f*wash)+pop*(.025f+.115f*wash),wet)
                +wet*(gut+dark*((.063f+.058f*blow+.069f*doublet)*voice+blow*hiss*.32f)+cry*(.11f*Sin(call)+.062f*Sin(2*call+low)+.18f*hiss));
        }
    }
}

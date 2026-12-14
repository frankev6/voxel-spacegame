using UnityEngine;

namespace Game.App.Drywake
{
    // Only scalar gain targets cross from the simulation to the sound thread.
    internal sealed class ExpeditionSound
    {
        volatile float first,second,third,answer,cable,drop;
        float a,b,c,d,e,f,phase,counter,rumble;

        internal float DropGain => drop;

        internal void Follow(Valley world,Vector3 at,bool muted)
        {
            var j=world.Journeys;
            float volume=muted?0:Mathf.Clamp01((166-Vector3.Distance(at,BoneChoir.Stage))*.008f);
            first=j.Voice(0)*volume;
            second=j.Voice(1)*volume;
            third=j.Voice(2)*volume;
            answer=j.Answer<0?0:volume*Mathf.Clamp01(j.Answer/25f)*Mathf.Clamp01((560-j.Answer)/160f);
            var ferry=world.Rocks.Crossing;
            cable=muted?0:Mathf.Clamp01(1-Vector3.Distance(at,ferry.Position)/112f)*
                (.18f+Mathf.Clamp01(ferry.Velocity.magnitude/8));
            drop=muted || !j.Water ? 0 : Mathf.Clamp01(1-Vector3.Distance(at,j.Leak)/19f)*
                Mathf.Clamp01((55-world.Sim.Tick%60)/12f)*Mathf.Clamp01((world.Sim.Tick%60-37)/3f);
        }

        internal float Mix(float dt,float noise)
        {
            if (a+b+c+d+e+f+first+second+third+answer+cable+drop<.0001f) return 0;
            float s=dt*24;
            a+=s*(first-a); b+=s*(second-b); c+=s*(third-c);
            d+=s*(answer-d); e+=s*(cable-e); f+=dt*110*(drop-f);
            phase+=dt*55;
            if (phase>=1) phase-=1;
            float x=phase*6.2831853f;
            counter+=dt*(83+f*830+e*14);
            if (counter>=1) counter-=1;
            rumble+=dt*420*(noise-rumble);
            float y=counter*6.2831853f;
            return .083f*(a*Mathf.Sin(2*x)+b*Mathf.Sin(3*x)+c*Mathf.Sin(4*x))+
                d*(.106f*Mathf.Sin(x)+.052f*Mathf.Sin(2*x)+.19f*rumble)+
                e*(.026f*Mathf.Sin(y)+.13f*rumble)+.052f*f*Mathf.Sin(y);
        }
    }
}

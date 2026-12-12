using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Procedural engine, tyre wash and transient impacts. No samples or content catalogue.</summary>
    [RequireComponent(typeof(AudioSource))]
    internal sealed class MotorAudio : MonoBehaviour
    {
        volatile float rpm, wind, level, jet, scrub, room;
        readonly float[] echo=new float[3863];
        int cursor;
        uint last;
        volatile int knock;
        int heard;
        float phase, filtered, target, low, burst, sampleLength, spool, whistle, air, rush;
        uint sequence = 617u;

        void Awake() => sampleLength = 1f / Mathf.Max(8000,AudioSettings.outputSampleRate);

        internal void Follow(Valley valley,float throttle,bool quiet)
        {
            var sim=valley.Sim;
            var rig=sim.Active;
            var body=rig?.Body??sim.Diver;
            float speed=body.Velocity.magnitude;
            var gust=valley.Rocks.Wind(body.Position,sim.Tick/60f);
            float load=Mathf.Abs(throttle);
            rpm=rig==null ? 27 : (rig.Design==9 ? 20 : 38)+57*Mathf.Repeat(speed/15f,1)+speed+load*17;
            jet=!quiet && (sim.Flying || rig!=null && rig.Motion.Boosting) ? .105f : 0;
            level=quiet || rig==null ? 0 : .046f+.095f*load;
            float pressure=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,68,speed));
            wind=quiet ? 0 : Mathf.Clamp(.003f*gust.magnitude+.23f*pressure,.007f,.26f);
            room=!quiet && valley.Trace(body.Position+Vector3.up*1.8f,Vector3.up,14,out _,rig,true) ? .34f : 0;
            float road=0;
            if (rig!=null)
                foreach (var tire in rig.Motion.Contacts)
                    if (tire.Grounded)
                        road=Mathf.Max(road,(tire.Surface==GroundSurface.Brine?.18f:tire.Surface==GroundSurface.Sand?.12f:.071f)*
                            Mathf.Clamp01(speed/20)+Mathf.Clamp01(Mathf.Abs(tire.Slip)*.15f)*.09f);
            scrub=quiet ? 0 : road;
            if (!quiet && sim.Impact>5 && sim.Tick>last+11) { knock++; last=sim.Tick; }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (knock != heard) { heard = knock; burst = .7f; }
            float dt = sampleLength;
            for (int i = 0; i < data.Length; i+=channels)
            {
                target += (rpm-target)*dt*13;
                phase += target*dt;
                if (phase > 1) phase -= 1;
                float x = phase*6.2831853f;
                float noise = ((sequence = unchecked(sequence*1664525+1013904223))>>8)*(2f/16777216f)-1;
                low += (noise-low)*.07f;
                float motor = Mathf.Sin(x)+.4f*Mathf.Sin(2*x+.4f)+.17f*Mathf.Sin(4*x)+.07f*Mathf.Sin(9*x);
                filtered += (level-filtered)*dt*23;
                float sample = motor*filtered*(.68f+.42f*low) + (wind+burst)*low + jet*(noise*.31f+low);
                // A spool rises behind the initial crack. Keep the higher air
                // band under the motor at low speed and expose it on the salt.
                spool+=(jet-spool)*dt*(jet>spool ? 19f : 6f);
                whistle+=(173+spool*2200f+wind*480f)*dt;
                if (whistle>=1) whistle-=1;
                air+=(noise-air)*.32f;
                rush+=(wind-rush)*dt*7f;
                sample+=spool*(.38f*Mathf.Sin(whistle*6.28318f)+.67f*air)+rush*(air-low)*.83f;
                sample+=scrub*(noise*.39f+low)+room*echo[cursor];
                echo[cursor]=sample;
                cursor=(cursor+1)%echo.Length;
                burst *= 1-19*dt;
                for (int c = 0; c < channels; ++c) data[i+c] = Mathf.Clamp(sample,-.94f,.94f);
            }
        }
    }
}

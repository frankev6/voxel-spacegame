using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Procedural engine, tyre wash and transient impacts. No samples or content catalogue.</summary>
    [RequireComponent(typeof(AudioSource))]
    internal sealed class MotorAudio : MonoBehaviour
    {
        volatile float rpm, wind, level, jet;
        volatile int knock;
        int heard;
        float phase, filtered, target, low, burst, sampleLength;
        uint sequence = 617u;

        void Awake() => sampleLength = 1f / Mathf.Max(8000,AudioSettings.outputSampleRate);

        internal void Follow(DriveSimulation sim, float throttle, bool quiet)
        {
            float speed = Mathf.Abs(sim.Speed);
            float ratio = Mathf.Clamp01(speed/55);
            rpm = 34 + 67 * Mathf.Repeat(speed/16f,1) + 33*ratio + 15*Mathf.Abs(throttle);
            jet = !quiet && (sim.Boosting || sim.Flying) ? .14f : 0;
            level = quiet ? 0 : sim.OnFoot ? .02f/(1+.1f*(sim.Diver.Position-sim.Car.Position).sqrMagnitude) :
                .053f+.11f*Mathf.Abs(throttle);
            wind = quiet ? 0 : .013f+(sim.OnFoot?.02f:ratio*.17f+Mathf.Clamp01(sim.Slip*.14f)*.084f);
            if (!quiet && sim.Impact > 9) knock++;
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
                burst *= 1-19*dt;
                for (int c = 0; c < channels; ++c) data[i+c] = sample;
            }
        }
    }
}

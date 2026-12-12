using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Presentation only. Tyre and exhaust plumes in world space leave a readable trail at speed.</summary>
    internal sealed class Slipstream
    {
        readonly ParticleSystem motes;
        uint state = 413;
        float Next() => ((state = unchecked(1664525*state+1013904223))>>8)*(1f/16777216f);
        float flow;
        int lastTick;

        internal Slipstream(Material dust)
        {
            motes = new GameObject("Drift").AddComponent<ParticleSystem>();
            motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = motes.emission;
            emission.enabled = false;
            var shape = motes.shape;
            shape.enabled = false;
            var life = motes.colorOverLifetime;
            life.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[] { new GradientAlphaKey(.94f,0),new GradientAlphaKey(.43f,.4f),new GradientAlphaKey(0,1) });
            life.color = gradient;
            var size = motes.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.36f,1,1.6f));
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = dust;
            motes.Play();
        }

        void Puff(Vector3 p, Vector3 v, float width, float age, Color32 color)
        {
            motes.Emit(new ParticleSystem.EmitParams {
                position = p, velocity = v, startSize = width, startLifetime = age, startColor = color
            },1);
        }

        internal void Render(DriveSimulation s, int tick)
        {
            float step = Mathf.Min(.075f,(tick-lastTick)*DriveSimulation.TickDelta);
            lastTick = tick;
            var car = s.Car;
            flow += step * Mathf.Min(120,Mathf.Abs(s.Speed)*2.7f+s.Slip*3);
            while (flow >= 1)
            {
                flow--;
                if (!s.Grounded) continue;
                var side = Next() > .5f ? 1 : -1;
                Vector3 offset = car.Rotation * new Vector3(side*1.31f,.18f,-1.92f);
                Puff(car.Position+offset-car.Velocity*(Next()*step),new Vector3(side*Next()*2,Next()*1.7f+.4f,Next()),
                    1.8f+Next()*1.4f,.64f+Next()*.56f,new Color32(223,151,92,104));
            }
            if (s.Boosting || s.Flying)
            {
                var body = s.Flying ? s.Diver : s.Car;
                for (int i = -1; i <= 1; i+=2)
                {
                    Vector3 p = s.Flying ? new Vector3(i*.24f,1,-.39f) : new Vector3(i*.75f,1,-2.5f);
                    Vector3 velocity = s.Flying ? Vector3.down : Vector3.back;
                    Puff(body.Position+body.Rotation*p,body.Rotation*velocity*9,.67f,.12f,new Color32(255,151,53,242));
                }
            }
        }
    }
}

using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Presentation only. Tyre and exhaust plumes in world space leave a readable trail at speed.</summary>
    internal sealed class Slipstream : System.IDisposable
    {
        readonly ParticleSystem motes;
        uint state = 413;
        float Next() => ((state = unchecked(1664525*state+1013904223))>>8)*(1f/16777216f);
        float flow, ambient, stepDistance;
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

        void Breeze(Badlands world,Vector3 p,float seconds,float dt)
        {
            world.Animate(seconds);
            ambient += dt*94;
            while (ambient >= 1)
            {
                ambient--;
                float radius = 6+Next()*68;
                float angle = Next()*Mathf.PI*2;
                var q = p+new Vector3(radius*Mathf.Cos(angle),28,radius*Mathf.Sin(angle));
                if (!world.Sample(q,75,out var ground) || ground.Surface == GroundSurface.Metal ||
                    ground.Surface == GroundSurface.Brine) continue;
                var wind = world.Wind(ground.Point+Vector3.up*.55f,seconds);
                if (wind.sqrMagnitude < 6) continue;
                var v = Vector3.ProjectOnPlane(wind,ground.Normal);
                Puff(ground.Point+Vector3.up*(.12f+Next()*.37f),v,.92f+Next()*3,1.25f,new Color32(236,175,116,47));
                for (int i = 0; i < 3; ++i)
                    Puff(ground.Point+Vector3.up*.16f,v*(.88f+.2f*Next())+Vector3.up*Next(),.027f+Next()*.063f,
                        .36f+Next()*.5f,new Color32(232,181,114,185));
            }
        }

        internal void Render(DriveSimulation s,int tick,Badlands world)
        {
            float step = Mathf.Clamp((tick-lastTick)*DriveSimulation.TickDelta,0,.075f);
            lastTick = tick;
            var body = s.OnFoot ? s.Diver : s.Active.Body;
            float seconds = tick*DriveSimulation.TickDelta;
            Breeze(world,body.Position,seconds,step);
            if (step <= 0) return;
            var wind = world.Wind(body.Position+Vector3.up,seconds);
            if (s.OnFoot && s.DiverGrounded)
            {
                stepDistance += body.Velocity.magnitude*step;
                if (stepDistance > 1.1f)
                {
                    stepDistance = 0;
                    Puff(body.Position+Vector3.up*.09f,wind*.24f+Vector3.up*.34f,.39f,.43f,new Color32(209,159,103,74));
                }
            }
            if (s.Flying)
            {
                for (int i = -1; i <= 1; i+=2)
                {
                    Vector3 p = body.Position+body.Rotation*new Vector3(i*.24f,1,-.39f);
                    Puff(p,body.Rotation*Vector3.down*9+wind*.22f,.48f,.12f,new Color32(166,217,255,242));
                    if (world.Sample(p,3,out var ground))
                        Puff(ground.Point+Vector3.up*.1f,wind*.44f+Vector3.right*i*3+Vector3.up,.88f,.67f,new Color32(229,163,96,104));
                }
            }
            if (s.Impact > 7)
                for (int i = 0; i < 5; ++i)
                    Puff(s.ImpactPoint,s.ImpactNormal*(Next()*4)+wind*.24f,1.3f,.68f,new Color32(219,155,89,138));
            if (s.OnFoot) return;
            var motion = s.Active.Motion;
            flow += step*Mathf.Min(98,Mathf.Abs(motion.Speed)*2.5f+motion.Slip*3);
            while (flow >= 1 && motion.Contacts.Count > 0)
            {
                flow--;
                var c = motion.Contacts[(int)(Next()*motion.Contacts.Count)];
                if (!c.Grounded || c.Load <= 0) continue;
                bool water = c.Surface == GroundSurface.Brine;
                var v = wind*.5f+c.Normal*(.5f+Next()*1.6f)-c.Velocity*.16f;
                Puff(c.Point+c.Normal*.1f,v,1.1f+Next()*.91f,.9f,
                    water ? new Color32(175,225,242,129) : new Color32(219,157,94,96));
            }
        }

        public void Dispose()
        {
            if (motes) UnityEngine.Object.Destroy(motes.gameObject);
        }
    }
}

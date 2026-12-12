using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Presentation only. Tyre and exhaust plumes in world space leave a readable trail at speed.</summary>
    internal sealed class Slipstream : System.IDisposable
    {
        readonly ParticleSystem motes, grit;
        readonly Material shards;
        readonly TreadMarks tracks;
        readonly TurbineTrail burners;
        uint revision;
        uint state = 413;
        float Next() => ((state = unchecked(1664525*state+1013904223))>>8)*(1f/16777216f);
        float ambient, stepDistance;
        int lastTick;

        internal Slipstream(Material dust,Transform pack = null)
        {
            tracks = new TreadMarks(dust);
            burners = new TurbineTrail(dust,pack);
            motes = Clouds("Drift",dust,false);
            shards = new Material(dust);
            shards.SetFloat("_Print",4);
            grit = Clouds("Salt and gravel",shards,true);
        }

        static ParticleSystem Clouds(string name,Material dust,bool ballistic)
        {
            var motes = new GameObject(name).AddComponent<ParticleSystem>();
            motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = ballistic ? 780 : 1400;
            main.gravityModifier = ballistic ? 1.8f : 0;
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
            size.enabled = !ballistic;
            size.size = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.36f,1,1.6f));
            var renderer = motes.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = dust;
            // Let the feathered foot of the plume meet the road instead of its
            // dense centre. Ballistic grains remain centred on their own paths.
            if (!ballistic) renderer.pivot = Vector3.up*.29f;
            motes.Play();
            return motes;
        }

        void Puff(Vector3 p, Vector3 v, float width, float age, Color32 color)
        {
            var system = width < .15f ? grit : motes;
            system.Emit(new ParticleSystem.EmitParams {
                position = p, velocity = v, startSize = width, startLifetime = age, startColor = color
            },1);
        }

        void Breeze(Badlands world,Vector3 p,float seconds,float dt)
        {
            world.Animate(p,seconds);
            ambient += dt*94;
            while (ambient >= 1)
            {
                ambient--;
                float radius = 3+Next()*78;
                float angle = Next()*Mathf.PI*2;
                var q = p+new Vector3(radius*Mathf.Cos(angle),28,radius*Mathf.Sin(angle));
                if (!world.Sample(q,75,out var ground) || ground.Surface == GroundSurface.Metal ||
                    ground.Surface == GroundSurface.Brine) continue;
                var wind = world.Wind(ground.Point+Vector3.up*.55f,seconds);
                if (wind.sqrMagnitude < 6) continue;
                var v = Vector3.ProjectOnPlane(wind,ground.Normal);
                if (ground.Surface == GroundSurface.Sand)
                {
                    var lee = ground.Point+Vector3.up*6+wind.normalized*6;
                    if (world.Sample(lee,25,out var next) && next.Point.y < ground.Point.y-1.15f)
                        for (int j = 0; j < 4; ++j)
                            Puff(ground.Point+Vector3.up*(.3f+.39f*j),wind*(.75f+.12f*j)+Vector3.up*Next(),
                                2.4f+Next()*2.1f,2.3f,new Color32(239,186,121,62));
                }
                Puff(ground.Point+Vector3.up*(.12f+Next()*.37f),v,.92f+Next()*3,1.25f,new Color32(236,175,116,47));
                for (int i = 0; i < 3; ++i)
                    Puff(ground.Point+Vector3.up*.16f,v*(.88f+.2f*Next())+Vector3.up*Next(),.027f+Next()*.063f,
                        .36f+Next()*.5f,new Color32(232,181,114,185));
            }
        }

        readonly Vector4[] patches = new Vector4[8];

        // Project the local contact into the presented pose, including while the clock is between ticks.
        void ContactShadows(MotorPool ride)
        {
            int n = 0;
            foreach (var contact in ride.Motion.Contacts)
            {
                if (!contact.Grounded || contact.Hover) continue;
                var hub = contact.Part.Center+contact.Mount.Axis*contact.Travel;
                var point = ride.Root.TransformPoint(hub)-contact.Normal*contact.Radius;
                patches[n++] = new Vector4(point.x,point.y,point.z,1f/(contact.Radius*contact.Radius));
                if (n==patches.Length) break;
            }
            Shader.SetGlobalVectorArray("_TyrePatch",patches);
            Shader.SetGlobalInteger("_TyresDown",n);
        }

        internal void Render(DriveSimulation s,int tick,Badlands world)
        {
            GarageView.RoadLights(s.Active);
            var nose = s.Active ?? s.Rides[0];
            if (s.OnFoot)
            {
                float best=float.MaxValue;
                foreach (var candidate in s.Rides)
                {
                    float distance=(candidate.Body.Position-s.Diver.Position).sqrMagnitude;
                    if (distance>=best) continue;
                    best=distance;
                    nose=candidate;
                }
            }
            ContactShadows(nose);
            Shader.SetGlobalVector("_Underbody",nose.Root.position);
            Shader.SetGlobalVector("_Bonnet",nose.Body.Rotation*Vector3.forward);
            float step = Mathf.Clamp((tick-lastTick)*DriveSimulation.TickDelta,0,.075f);
            lastTick = tick;
            var body = s.OnFoot ? s.Diver : s.Active.Body;
            float seconds = tick*DriveSimulation.TickDelta;
            burners.Render(s,world,seconds);
            Breeze(world,body.Position,seconds,step);
            if (step <= 0) return;
            var wind = world.Wind(body.Position+Vector3.up,seconds);
            if (revision != world.Revision)
            {
                revision = world.Revision;
                if (world.LastRemoval > 0)
                {
                    int count = Mathf.Clamp(world.LastRemoval/2,4,38);
                    for (int i = 0; i < count; ++i)
                    {
                        Vector3 drift = new Vector3(Next()-.5f,Next(),Next()-.5f)*7;
                        Puff(world.LastCut,drift+wind*.38f,.04f+Next()*.093f,.77f,new Color32(144,77,49,245));
                        if (i%4 == 0) Puff(world.LastCut,drift*.4f+wind*.35f,2.7f,1.23f,new Color32(203,133,82,87));
                    }
                }
            }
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
                    Vector3 p = burners.Visible ? burners.Outlet(i) : body.Position+body.Rotation*new Vector3(i*.25f,1,-.334f);
                    Puff(p,body.Rotation*Vector3.down*9+wind*.22f,.48f,.12f,new Color32(166,217,255,242));
                    if (world.Sample(p,3,out var ground))
                        Puff(ground.Point+Vector3.up*.1f,wind*.44f+Vector3.right*i*3+Vector3.up,.88f,.67f,new Color32(229,163,96,104));
                }
            }
            if (s.Impact > 7)
                for (int i = 0; i < 5; ++i)
                    Puff(s.ImpactPoint,s.ImpactNormal*(Next()*4)+wind*.24f,1.3f,.68f,new Color32(219,155,89,138));
            foreach (var ride in s.Rides)
            {
                float distance = (ride.Body.Position-body.Position).sqrMagnitude;
                if (distance > 135*135) continue;
                var gust = world.Wind(ride.Body.Position+Vector3.up,seconds);
                int slot = ride.Design*16;
                foreach (var c in ride.Motion.Contacts)
                {
                    tracks.Roll(tick,slot++,c,ride.Body);
                    if (!c.Grounded || c.Load <= 0) continue;
                    float speed = c.Velocity.magnitude;
                    bool water = c.Surface == GroundSurface.Brine;
                    bool rock = c.Surface == GroundSurface.Rock;
                    bool steel = c.Surface == GroundSurface.Metal;
                    bool sand = c.Surface == GroundSurface.Sand;
                    float slip = Mathf.Clamp01(c.Slip*.19f);
                    float grains = sand ? 1.23f : steel ? .08f : rock ? .38f : water ? 1.3f : .76f;
                    float amount = grains*(speed+slip*15)*Mathf.Clamp(c.Load,.45f,1.7f);
                    if (c.Hover) amount = amount*.82f+(steel ? 0 : 8);
                    if (distance>50*50) amount *= .26f;
                    if (speed<.3f && !c.Hover && c.Impact < 4) continue;
                    float rush = Mathf.Clamp01(speed / 32f);
                    int count = Mathf.Min(7,Mathf.FloorToInt(amount*step*(1.36f+rush)+Next()))+(c.Impact > 4 ? 4 : 0);
                    for (int i = 0; i < count; ++i)
                    {
                        var side = ride.Body.Rotation*Vector3.right;
                        // Scatter along the patch's swept distance. A second,
                        // lighter plume drifts outwards while gravel arcs back.
                        float fraction = (i+Next())/count;
                        var tangent = Vector3.ProjectOnPlane(c.Velocity,c.Normal);
                        var p = c.Point-tangent*(step*fraction)+side*(c.Width*(Next()-.5f));
                        p += c.Normal*(.055f+.15f*Next());
                        float sweep = (Next()-.5f)*(water ? 8 : 2+slip*4+2*rush);
                        float kick = Mathf.Min(6,.14f*c.Impact+Next()*(water ? 4 : 1.5f+rush));
                        var velocity = gust*(.24f+.37f*Next())+c.Normal*kick-tangent*(.04f+.13f*Next())+side*sweep;
                        Color32 pigment = water ? new Color32(176,216,239,108) :
                            c.Surface == GroundSurface.Salt ? new Color32(221,204,175,64) :
                            new Color32(228,158,96,(byte)(42+39*Next()+48*slip));
                        if (!steel)
                            Puff(p,velocity,(c.Hover ? 1.5f : .86f)+Next()*1.42f+rush*.6f,
                                water ? .67f : .81f+Next()*.79f,pigment);
                        if (c.Powered || water || c.Impact > 4)
                        {
                            int chips = water || steel ? 1 : 2+(int)(Next()*(3+rush));
                            for (int j=0;j<chips;j++)
                                Puff(p,velocity+c.Normal*(.8f+Next()*2.8f)+side*(Next()-.5f)*3,
                                    .038f+Next()*.077f,.32f+.24f*Next(),
                                    water ? new Color32(195,233,255,211) :
                                    c.Surface == GroundSurface.Salt ? new Color32(231,207,164,231) :
                                    (j&1)==0 ? new Color32(139,79,49,245) : new Color32(238,157,65,236));
                        }
                    }
                }
            }
            tracks.Flush(world);
        }

        public void Dispose()
        {
            burners.Dispose();
            tracks.Dispose();
            if (motes) UnityEngine.Object.Destroy(motes.gameObject);
            if (grit) UnityEngine.Object.Destroy(grit.gameObject);
            if (shards) UnityEngine.Object.Destroy(shards);
        }
    }
}

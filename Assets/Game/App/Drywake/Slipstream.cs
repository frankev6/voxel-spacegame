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
        internal JetOutlets Sockets { set => burners.Sockets=value; }
        readonly Floodline flood;
        readonly ContactHistory<(Fitting part,float until)> wet = new();
        uint revision;
        uint state = 413;
        float Next() => ((state = unchecked(1664525*state+1013904223))>>8)*(1f/16777216f);
        float ambient, stepDistance;
        int lastTick;

        internal Slipstream(Material dust,Transform pack,Material surface,Transform eye)
        {
            tracks = new TreadMarks(dust);
            burners = new TurbineTrail(dust,pack,eye);
            flood = new Floodline(dust,surface);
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
            // Emit by hand and age on drive ticks so dust stays with a paused tyre.
            motes.Play(false);
            motes.Pause(false);
            return motes;
        }

        void Puff(Vector3 p, Vector3 v, float width, float age, Color32 color, float roll=0)
        {
            var system = width < .15f ? grit : motes;
            system.Emit(new ParticleSystem.EmitParams {
                position = p, velocity = v, startSize = width, startLifetime = age, startColor = color, rotation = roll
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
                if (Sand.Rushes(q.x,q.z)>.17f)
                {
                    Puff(ground.Point+Vector3.up*(.6f+Next()*.7f),v*.43f+Vector3.up*Next(),
                        .033f+Next()*.037f,.58f,new Color32(242,231,149,202));
                    continue;
                }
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

        internal void Render(DriveSimulation s,int tick,Badlands world,float frameTime)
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
            burners.Render(s,world,seconds,frameTime);
            if (step > 0)
            {
                motes.Simulate(step,false,false,false);
                grit.Simulate(step,false,false,false);
            }
            Breeze(world,body.Position,seconds,step);
            var wind = world.Wind(body.Position+Vector3.up,seconds);
            flood.Update(world,body.Position,seconds,wind);
            if (step <= 0) { flood.Flush(); return; }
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
            if (s.OnFoot && s.DiverGrounded && !s.OnDeck)
            {
                stepDistance += body.Velocity.magnitude*step;
                if (stepDistance > 1.1f)
                {
                    stepDistance = 0;
                    if (body.Position.y<.1f && Sand.Surface(body.Position.x,body.Position.z)==GroundSurface.Brine)
                    {
                        flood.Ripple(body.Position,.91f);
                        Puff(new Vector3(body.Position.x,Sand.WaterLevel+.07f,body.Position.z),
                            wind*.12f+Vector3.up*1.2f,.41f,.34f,new Color32(181,239,247,135));
                    }
                    else Puff(body.Position+Vector3.up*.09f,wind*.24f+Vector3.up*.34f,.39f,.43f,new Color32(209,159,103,74));
                }
            }
            // Match the soft exhaust and dust to the same taper as the visible core.
            float pressure = burners.PackPressure;
            if (s.OnFoot && pressure > 0)
            {
                for (int i = -1; i <= 1; i+=2)
                {
                    Vector3 p = burners.Visible ? burners.Outlet(i) : body.Position+body.Rotation*new Vector3(i*.25f,1,-.334f);
                    if(Sounding.Submerged(p)) continue;
                    Puff(p,body.Rotation*Vector3.down*(5+4*pressure)+wind*.22f,.2f+.24f*pressure,.12f,
                        new Color32(194,202,255,(byte)(150*pressure)));
                    if (world.Sample(p,3,out var ground))
                        Puff(ground.Point+Vector3.up*.1f,wind*.44f+Vector3.right*i*3+Vector3.up,.88f,.67f,new Color32(229,163,96,(byte)(104*pressure)));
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
                flood.Hull(ride);
                int patch=0;
                foreach (var c in ride.Motion.Contacts)
                {
                    flood.Roll(ride.Design,patch,c);
                    tracks.Roll(tick,ride.Design,patch,c,ride.Body);
                    ref var tyre=ref wet.At(ride.Design,patch++);
                    if (tyre.part!=c.Part) tyre=(c.Part,0);
                    if (!c.Grounded || c.Load <= 0) continue;
                    float speed = c.Velocity.magnitude;
                    bool water = c.Surface == GroundSurface.Brine;
                    bool rock = c.Surface == GroundSurface.Rock;
                    bool steel = c.Surface == GroundSurface.Metal;
                    bool sand = c.Surface == GroundSurface.Sand;
                    bool grass = !steel && !rock && flood.Bend(c.Point,c.Velocity,c.Width,step);
                    if (grass)
                    {
                        for (int j=0;j<5;j++)
                            Puff(c.Point+Vector3.up*.72f,gust*.33f+Vector3.up*(2+Next()*3)-c.Velocity*.09f,
                                .043f+Next()*.065f,.4f+Next()*.42f,j<3 ? new Color32(242,221,115,232) :
                                new Color32(102,169,114,230));
                    }
                    if (water)
                    {
                        tyre.until=seconds+1.18f;
                        Spray(c,gust,step,speed);
                        continue;
                    }
                    if (tyre.until>seconds && Next()<(tyre.until-seconds)*step*22)
                        Puff(c.Point+Vector3.up*.24f,c.Velocity*.13f+Vector3.up*1.6f,.056f,.31f,
                            new Color32(179,223,239,187));
                    if (grass || !rock && !steel && Sand.Rushes(c.Point.x,c.Point.z)>.29f) continue;
                    float slip = Mathf.Clamp01(c.Slip*.19f);
                    float grains = sand ? 1.23f : steel ? .08f : rock ? .38f : .76f;
                    float amount = grains*(speed+slip*15)*Mathf.Clamp(c.Load,.45f,1.7f);
                    if (c.Hover) amount = amount*.82f+(steel ? 0 : 8);
                    if (distance>50*50) amount *= .26f;
                    if (speed<.3f && !c.Hover && c.Impact < 4) continue;
                    float rush = Mathf.Clamp01(speed / 32f);
                    int count = Mathf.Min(7,Mathf.FloorToInt(amount*step*(1.36f+rush)+Next()))+(c.Impact > 4 ? 4 : 0);
                    // A loaded tyre flings grains even while coasting. Keep this
                    // independent of the broad dust rate so the road stays visible.
                    int spray = (sand || c.Surface==GroundSurface.Hardpack) && !c.Hover && speed>2 && distance<38*38
                        ? Mathf.Min(5,(int)(step*Mathf.Min(52,speed*5.5f)*Mathf.Clamp(c.Load,.5f,1.45f)+Next())) : 0;
                    int bursts = Mathf.Max(count,spray);
                    for (int i = 0; i < bursts; ++i)
                    {
                        var side = ride.Body.Rotation*Vector3.right;
                        // Scatter along the patch's swept distance. A second,
                        // lighter plume drifts outwards while gravel arcs back.
                        float fraction = (i+Next())/bursts;
                        var tangent = Vector3.ProjectOnPlane(c.Velocity,c.Normal);
                        var p = c.Point-tangent*(step*fraction)+side*(c.Width*(Next()-.5f));
                        float height = .055f+.15f*Next();
                        p += c.Normal*height;
                        float sweep = (Next()-.5f)*(2+slip*4+2*rush);
                        float kick = Mathf.Min(6,.14f*c.Impact+Next()*(1.5f+rush));
                        var velocity = gust*(.24f+.37f*Next())+c.Normal*kick-tangent*(.04f+.13f*Next())+side*sweep;
                        Color32 pigment = c.Surface == GroundSurface.Salt ? new Color32(221,204,175,64) :
                            new Color32(228,158,96,(byte)(42+39*Next()+48*slip));
                        if (i<count && !steel)
                            Puff(p,velocity,(c.Hover ? 1.5f : .86f)+Next()*1.42f+rush*.6f,
                                .81f+Next()*.79f,pigment);
                        if (i<spray || c.Powered || c.Impact > 4)
                        {
                            // Release loose gravel where the tread leaves the patch.
                            // Reverse swaps the trailing edge without swapping the wheels.
                            var back=i<spray ? -tangent.normalized : Vector3.zero;
                            // Start outside the tyre arc at this chip’s height.
                            float edge = Mathf.Sqrt(Mathf.Max(0f,height*(2*c.Radius-height)));
                            var lip=p+back*(edge+.04f);
                            // A tread shoulder sheds some grit outside the next
                            // wheel's path. A centred bike scatters both ways.
                            float offset = Vector3.Dot(c.Point-ride.Body.Position,side);
                            float outboard = Mathf.Clamp(offset / Mathf.Max(.1f,c.Width),-1f,1f);
                            int chips = steel ? 1 : 2+(int)(Next()*(3+rush));
                            for (int j=0;j<chips;j++)
                            {
                                var lift=c.Normal*(.8f+Next()*2.8f)+side*(Next()-.5f)*(i<spray ? 5 : 3);
                                if (i<spray && (j&1)==0)
                                    lift += side*(outboard*(1.4f+1.8f*rush));
                                var throwSpeed=back*(Mathf.Min(8,speed*.88f)*(.51f+.49f*Next()));
                                float width=(i<spray ? .051f : .038f)+Next()*.086f;
                                var origin=lip+side*(c.Width*.22f*Mathf.Sin(lift.y*9));
                                Puff(origin,velocity+lift+throwSpeed,width,.32f+.24f*Next(),
                                    c.Surface == GroundSurface.Salt ? new Color32(231,207,164,231) :
                                    (j&1)==0 ? new Color32(139,79,49,245) : new Color32(238,157,65,236),
                                    lift.x*67+lift.y*113+lift.z*29);
                            }
                        }
                    }
                }
            }
            tracks.Flush(world);
            flood.Flush();
        }

        void Spray(WheelContact c,Vector3 wind,float dt,float speed)
        {
            var travel = Vector3.ProjectOnPlane(c.Velocity,Vector3.up);
            var side=Vector3.Cross(Vector3.up,travel.normalized);
            float force= Mathf.Clamp01((speed+.57f*c.Slip+c.Impact)*.049f);
            float rate=(c.Hover ? 14 : 0)+force*109*Mathf.Clamp(c.Load,.4f,1.65f);
            int count=Mathf.Min(12,(int)(dt*rate+Next()))+(c.Impact>4 ? 7 : 0);
            for (int j=0;j<count;j++)
            {
                float sign=Next()<.5f ? 1 : -1;
                var p=c.Point-travel*(dt*Next())+side*(sign*c.Width*.34f);
                p.y=Sand.WaterLevel+.08f;
                var jet=side*sign*(1+force*(1+Next()*4))+wind*.089f-travel*.11f;
                Puff(p,jet+Vector3.up*(1.3f+4.9f*force*Next()),.044f+.089f*Next(),.52f,
                    new Color32(201,243,255,231));
                if ((j&1)==0)
                    Puff(p,jet*.7f+Vector3.up*(.5f+force*1.4f),.39f+force*.74f,.45f,
                        new Color32(164,225,237,127));
            }
        }

        public void Dispose()
        {
            burners.Dispose();
            tracks.Dispose();
            flood.Dispose();
            if (motes) UnityEngine.Object.Destroy(motes.gameObject);
            if (grit) UnityEngine.Object.Destroy(grit.gameObject);
            if (shards) UnityEngine.Object.Destroy(shards);
        }
    }
}

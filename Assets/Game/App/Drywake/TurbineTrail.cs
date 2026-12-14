using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5.4. A hot throat travels with each intact nozzle. Only the far
    /// end of the flame and ejected sparks are carried away by the slipstream.</summary>
    internal sealed class TurbineTrail : System.IDisposable
    {
        const int Ports = 20, Spokes = 12;
        // Three idle rings, two hot rings, one distortion skirt and two
        // layers of gas, plus the full pool of crossed sparks. UInt16 mesh.
        const int Slices=12, Sparks=48, Quads=Ports*(Spokes*5+Slices*3+Sparks*2);
        const float PackScale = .552f;
        struct Ember
        {
            internal Vector3 Origin, Velocity, Ejection, Drag, Side;
            internal float Born, Life, Width, Span, Glow;
        }

        readonly Ember[] embers = new Ember[Ports*Sparks];
        int cursor, steps;
        uint lastTick;
        readonly Transform pack, eye;
        readonly GameObject root;
        readonly Mesh mesh;
        readonly Material surface;
        readonly List<Vector3> points = new List<Vector3>(Quads*4);
        readonly List<Vector4> heat = new List<Vector4>(Quads*4);
        readonly List<Color32> tones = new List<Color32>(Quads*4);
        readonly List<int> faces = new List<int>(Quads*6);
        readonly Vector2[] circle = new Vector2[Spokes+1];
        int count;
        float opacity;
        readonly Plumes plumes = new Plumes();
        internal float PackPressure => plumes.Pack;

        // Only the rendering spools up. Thrust, charge and impacts keep their
        // original tick. The two maps retain a fitting for at most one missed
        // frame, even if the workshop replaces it in exactly the same socket.
        internal sealed class Plumes
        {
            Dictionary<Fitting,float> previous = new(Ports), current = new(Ports);
            float dt, pack;
            Vector3 lastOrigin;
            internal float Pack => SmoothStep(0,1,pack);
            internal bool Cooling => previous.Count!=0;

            float Advance(float t,bool on) => MoveTowards(t,on ? 1 : 0,dt/(on ? .105f : .165f));

            internal void Begin(float frameTime,bool flying,Vector3 origin=default)
            {
                // Give a hitch at least two intermediate images on ignition.
                dt=Clamp(frameTime,0,.045f);
                // Even a fast ejection travels less than this in one update.
                // A return to the Switchyard must leave the afterglow behind.
                if ((origin-lastOrigin).sqrMagnitude>16*16) pack=0;
                lastOrigin=origin;
                pack=Advance(pack,flying);
                (previous,current)=(current,previous);
                current.Clear();
            }

            internal float Pressure(Fitting part,bool on)
            {
                if (part.Health<=0) return 0;
                previous.TryGetValue(part,out float t);
                t=Advance(t,on);
                if (t>0) current[part]=t;
                return SmoothStep(0,1,t);
            }
        }

        internal TurbineTrail(Material dust,Transform jets,Transform lens)
        {
            pack = jets;
            eye = lens;
            for (int i = 0; i <= Spokes; ++i)
                circle[i] = new Vector2(Cos(i*2*PI/Spokes),Sin(i*2*PI/Spokes));
            root = new GameObject("Turbine trails");
            surface = new Material(dust) { renderQueue = (int)RenderQueue.Transparent+12 };
            surface.SetFloat("_Print",3);
            mesh = new Mesh();
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = root.AddComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.sharedMaterial = surface;
        }

        internal static Vector3 Port(Transform pack,int sign) => pack.TransformPoint(new Vector3(.25f*sign,.823f,-.334f));
        internal JetOutlets Sockets;
        internal Vector3 Outlet(int sign) => Sockets?.Pack(sign)?.Position ?? Port(pack,sign);
        internal bool Visible => pack && pack.gameObject.activeInHierarchy;

        internal void Render(DriveSimulation sim,Badlands world,float seconds,float frameTime)
        {
            Sockets?.Begin();
            points.Clear();
            tones.Clear();
            heat.Clear();
            faces.Clear();
            count = 0;
            steps = (int)System.Math.Min(3u,sim.Tick-lastTick);
            lastTick = sim.Tick;
            var body = sim.OnFoot ? sim.Diver : sim.Active.Body;
            bool flying=sim.OnFoot && sim.Flying;
            plumes.Begin(frameTime,flying,body.Position);
            if (Visible && sim.OnFoot && PackPressure>0)
            {
                var wind = world.Wind(pack.position,seconds);
                for (int side = -1; side <= 1; side += 2)
                {
                    var port=Sockets?.Pack(side);
                    Nozzle(Outlet(side),port?.Direction ?? -pack.up,port?.Right ?? pack.right,wind,body.Velocity,
                        PackScale,PackPressure,flying,false,side*1.2f,seconds,port);
                }
            }
            // Give the pilot priority even if a workshop build fills every slot.
            if (sim.Active != null) Vehicle(sim.Active,world,seconds);
            foreach (var ride in sim.Rides)
            {
                if (count == Ports) break;
                if (ride == sim.Active || (ride.Body.Position-body.Position).sqrMagnitude > 90*90) continue;
                Vehicle(ride,world,seconds);
            }
            opacity=1;
            DrawEmbers(seconds);
            mesh.Clear();
            if (points.Count == 0) return;
            mesh.SetVertices(points);
            mesh.SetColors(tones);
            mesh.SetUVs(0,heat);
            mesh.SetTriangles(faces,0);
        }

        void Vehicle(MotorPool ride,Badlands world,float seconds)
        {
            bool pilotLight=ride.Design==GarageDesigns.Keel;
            if (!ride.Root || !pilotLight && !ride.Motion.Boosting && !plumes.Cooling) return;
            var wind = world.Wind(ride.Body.Position,seconds);
            foreach (var part in ride.Parts)
            {
                if (part.Health <= 0 || !GarageDesigns.IsJet(part.Type)) continue;
                bool jumpJet = part.Type == GarageDesigns.JumpJet;
                bool on = jumpJet ? ride.Motion.Jumping : ride.Motion.Boosting && !ride.Motion.Jumping;
                float pressure=plumes.Pressure(part,on);
                if (!pilotLight && pressure<=0) continue;
                var port=Sockets?.Jet(part);
                Vector3 axis = port?.Direction ?? -ride.Root.TransformDirection(GarageDesigns.ThrustAxis(part));
                Vector3 right = port?.Right ?? ride.Root.TransformDirection(GarageDesigns.Orientation(part)*Vector3.right);
                Vector3 p = port?.Position ?? ride.Root.TransformPoint(GarageDesigns.Nozzle(part));
                // Include the local sweep of the tail around the centre of mass during a slide.
                Nozzle(port!=null?p:p+axis*.009f,axis,right,wind,ride.VelocityAt(p),jumpJet ? 1.24f : 1f,
                    pressure,on,pilotLight,(part.Id%29)*2.4f,seconds,port);
                if (count == Ports) return;
            }
        }

        void Nozzle(Vector3 p,Vector3 axis,Vector3 right,Vector3 wind,Vector3 velocity,
            float scale,float pressure,bool firing,bool pilotLight,float phase,float seconds,JetOutlets.Port port)
        {
            if(Sounding.Submerged(p)) return;
            count++;
            var x = right*scale;
            var y = Vector3.Cross(axis,x);
            var white = new Color32(233,252,255,255);
            var aqua = new Color32(53,213,255,233);
            var amber = new Color32(255,119,31,171);
            if (pilotLight && pressure<1)
            {
                opacity=1-pressure;
                for (int i = 0; i < Spokes; ++i)
                {
                    Vector3 a = x*circle[i].x+y*circle[i].y;
                    Vector3 b = x*circle[i+1].x+y*circle[i+1].y;
                    Band(p,p,a,b,.122f,.151f,aqua,aqua);
                    Band(p,p,a,b,0,.059f,white,white);
                    Band(p,p,a,b,.059f,.115f,amber,new Color32(255,98,12,0));
                }
            }
            if (pressure<=0) return;
            if(port!=null) port.Flame=pressure;
            opacity=pressure;
            float widthScale=.17f+.83f*Sqrt(pressure);
            x*=widthScale;
            y*=widthScale;
            var air = wind-velocity;
            float speed = Clamp01(velocity.magnitude/68f);
            float beat = .68f*Sin(seconds*23+phase)+.32f*Sin(seconds*39-phase);
            float length = pressure*scale*(1.63f+.96f*speed+.075f*beat);
            var bend = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(air,axis)*.022f,.8f)*(scale*pressure);
            var flow = axis*length;
            var view=(eye.position-p).normalized;
            var across=Vector3.Cross(view,axis);
            if (across.sqrMagnitude<.0001f) across=right;
            across=across.normalized;
            float radius=widthScale*scale;

            // A blue lip stays attached even looking straight into the outlet.
            var blue=new Color32(16,84,253,246);
            var core=new Color32(83,150,255,255);
            for (int i=0;i<Spokes;i++)
            {
                var a=x*circle[i].x+y*circle[i].y;
                var b=x*circle[i+1].x+y*circle[i+1].y;
                Band(p,p,a,b,0,.137f,core,blue);
                Band(p,p,a,b,.137f,.211f,blue,new Color32(26,119,255,0));
            }

            // Carry two independent streams along the bent centreline. The
            // outer layer boils outwards, the hotter ribbon is narrower and
            // moves faster. Offset in depth so a grazing view has real volume.
            for (int layer=1;layer<=3;layer++)
            {
                float width=layer==1 ? 1.18f : layer==2 ? 1 : .72f;
                float phaseShift=phase+layer*3.7f;
                Vector3 a=p-across*(radius*.218f*width);
                Vector3 b=p+across*(radius*.218f*width);
                for (int j=1;j<=Slices;j++)
                {
                    float t=j/(float)Slices;
                    float spread=.218f+t*(.58f+.10f*speed);
                    var centre=p+flow*t+bend*(t*t);
                    centre+=across*(radius*t*.069f*Sin(t*14-seconds*14+phaseShift));
                    if (layer==3) centre+=view*(radius*.085f*t);
                    var side=across*(radius*spread*width);
                    int k=points.Count;
                    points.Add(a); points.Add(b); points.Add(centre+side); points.Add(centre-side);
                    var tint=new Color32(255,255,255,(byte)(255*pressure));
                    for (int n=0;n<4;n++) tones.Add(tint);
                    float v=(j-1)/(float)Slices;
                    heat.Add(new Vector4(layer,v,-1,phaseShift));
                    heat.Add(new Vector4(layer,v,1,phaseShift));
                    heat.Add(new Vector4(layer,t,1,phaseShift));
                    heat.Add(new Vector4(layer,t,-1,phaseShift));
                    Indices(k);
                    a=centre-side;
                    b=centre+side;
                }
            }

            // Cutting power stops new sparks immediately. Existing sparks
            // drift on independently while the gas column contracts.
            if (!firing) return;
            for (int i = 0; i < steps; ++i)
            {
                // Backtrack the outlet when several fixed ticks share one frame.
                float age = i*DriveSimulation.TickDelta;
                var origin = p-velocity*age;
                Emit(origin,axis,x,y,velocity,air,scale,seconds-age,phase);
                Emit(origin,axis,x,y,velocity,air,scale,seconds-age,phase+2.42f);
                if (Sin((seconds-age)*107f+phase)>.08f)
                    Emit(origin,axis,x,y,velocity,air,scale,seconds-age,phase+4.83f);
            }
        }

        void Emit(Vector3 p,Vector3 axis,Vector3 x,Vector3 y,Vector3 velocity,Vector3 air,
            float scale,float born,float phase)
        {
            // Emit in the moving nozzle frame and let coals peel away
            // from the edge. Existing flecks keep their launch direction.
            float scatter=Sin(phase*1.81f+born*187f);
            float angle=born*144f+phase+scatter;
            var side=x*Cos(angle)+y*Sin(angle);
            float pulse=Sin(born*52f+phase);
            var jet=axis*((14f+3.6f*pulse+1.8f*scatter)*scale)+side*(4.3f+2.6f*Sin(angle*1.47f));
            embers[cursor] = new Ember {
                Origin=p+side*.105f, Velocity=velocity+jet, Ejection=jet,
                Drag=(air-jet)*2.15f+Vector3.down*8f, Side=side, Born=born,
                Glow=opacity, Life=.194f+.046f*Cos(angle*.76f),
                Width=.018f+.006f*pulse-.004f*scatter, Span=.006f+.003f*scatter
            };
            cursor = (cursor+1)%embers.Length;
        }

        void DrawEmbers(float seconds)
        {
            for (int i = 0; i < embers.Length; ++i)
            {
                ref var e = ref embers[i];
                float t = seconds-e.Born;
                if (t < 0 || t >= e.Life) continue;
                float fade = 1f-t/e.Life;
                var head = e.Origin+(e.Velocity+e.Drag*(t*.5f))*t;
                if(Sounding.Submerged(head)) continue;
                var streak = (e.Ejection+e.Drag*t)*e.Span;
                var tail = head-streak;
                var across = Vector3.Cross(streak.normalized,e.Side);
                float width = e.Width*(.42f+.58f*fade);
                float shine=SmoothStep(0,1,Clamp01(t*23))*SmoothStep(0,1,Clamp01(fade*2.2f));
                var glow = new Color32(255,(byte)(77+119*fade),37,(byte)(255*shine*e.Glow));
                var ash = new Color32(255,61,9,0);
                Band(head,tail,e.Side,-e.Side,width,0,glow,ash);
                Band(head,tail,across,-across,width,0,glow,ash);
            }
        }

        void Band(Vector3 from,Vector3 to,Vector3 a,Vector3 b,float r,float s,Color32 start,Color32 end)
        {
            Quad(from+a*r,from+b*r,to+b*s,to+a*s,start,end);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 start,Color32 end)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            start.a=(byte)(start.a*opacity);
            end.a=(byte)(end.a*opacity);
            tones.Add(start); tones.Add(start); tones.Add(end); tones.Add(end);
            heat.Add(default); heat.Add(default); heat.Add(default); heat.Add(default);
            Indices(k);
        }

        void Indices(int k)
        {
            faces.Add(k); faces.Add(k+1); faces.Add(k+2);
            faces.Add(k); faces.Add(k+2); faces.Add(k+3);
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root);
            if (mesh) UnityEngine.Object.Destroy(mesh);
            if (surface) UnityEngine.Object.Destroy(surface);
        }
    }
}

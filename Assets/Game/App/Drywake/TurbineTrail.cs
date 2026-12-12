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
        // 12 sectors x 11 bands, three six-segment filaments and a crossed flash.
        // The remaining 28 quads per port cover the entire live ember pool.
        const int Ports = 20, Spokes = 12;
        const float PackScale = .552f;
        struct Ember
        {
            internal Vector3 Origin, Velocity, Ejection, Drag, Side;
            internal float Born, Life, Width, Span;
        }

        readonly Ember[] embers = new Ember[Ports*14];
        readonly Vector3[] path = new Vector3[7];
        readonly float[] widths = new float[7];
        readonly Color32[] pigment = new Color32[7];
        int cursor, steps;
        uint lastTick;
        readonly Transform pack;
        readonly GameObject root;
        readonly Mesh mesh;
        readonly Material surface;
        readonly List<Vector3> points = new List<Vector3>(Ports*720);
        readonly List<Vector2> heat = new List<Vector2>(Ports*720);
        readonly List<Color32> tones = new List<Color32>(Ports*720);
        readonly List<int> faces = new List<int>(Ports*1080);
        readonly Vector2[] circle = new Vector2[Spokes+1];
        int count;

        internal TurbineTrail(Material dust,Transform jets)
        {
            pack = jets;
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

        internal Vector3 Outlet(int sign) => pack.TransformPoint(new Vector3(.25f*sign,.823f,-.334f));
        internal bool Visible => pack && pack.gameObject.activeInHierarchy;

        internal void Render(DriveSimulation sim,Badlands world,float seconds)
        {
            points.Clear();
            tones.Clear();
            heat.Clear();
            faces.Clear();
            count = 0;
            steps = (int)System.Math.Min(3u,sim.Tick-lastTick);
            lastTick = sim.Tick;
            var body = sim.OnFoot ? sim.Diver : sim.Active.Body;
            if (Visible && sim.Flying && sim.OnFoot)
            {
                var wind = world.Wind(pack.position,seconds);
                for (int side = -1; side <= 1; side += 2)
                    Nozzle(Outlet(side),-pack.up,pack.right,wind,body.Velocity,PackScale,true,seconds);
            }
            // Give the pilot priority even if a workshop build fills every slot.
            if (sim.Active != null) Vehicle(sim.Active,world,seconds);
            foreach (var ride in sim.Rides)
            {
                if (count == Ports) break;
                if (ride == sim.Active || (ride.Body.Position-body.Position).sqrMagnitude > 90*90) continue;
                Vehicle(ride,world,seconds);
            }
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
            if (!ride.Root || ride.Design != GarageDesigns.Keel && !ride.Motion.Boosting) return;
            var wind = world.Wind(ride.Body.Position,seconds);
            foreach (var part in ride.Parts)
            {
                if (part.Health <= 0 || !GarageDesigns.IsJet(part.Type)) continue;
                bool bell = part.Type == GarageDesigns.Bell;
                bool on = bell ? ride.Motion.Jumping : ride.Motion.Boosting && !ride.Motion.Jumping;
                if (!on && ride.Design != GarageDesigns.Keel) continue;
                Vector3 axis = -ride.Root.TransformDirection(GarageDesigns.ThrustAxis(part));
                Vector3 right = ride.Root.TransformDirection(GarageDesigns.Orientation(part)*Vector3.right);
                Vector3 p = ride.Root.TransformPoint(GarageDesigns.Nozzle(part));
                // Include the local sweep of the tail around the centre of mass during a slide.
                Nozzle(p+axis*.009f,axis,right,wind,ride.VelocityAt(p),bell ? 1.24f : 1f,on,seconds);
                if (count == Ports) return;
            }
        }

        void Nozzle(Vector3 p,Vector3 axis,Vector3 right,Vector3 wind,Vector3 velocity,
            float scale,bool firing,float seconds)
        {
            float phase = count++*2.4f;
            var x = right*scale;
            var y = Vector3.Cross(axis,x);
            var white = new Color32(233,252,255,255);
            var aqua = new Color32(53,213,255,233);
            var blue = new Color32(18,98,239,0);
            var amber = new Color32(255,119,31,171);
            if (!firing)
            {
                for (int i = 0; i < Spokes; ++i)
                {
                    Vector3 a = x*circle[i].x+y*circle[i].y;
                    Vector3 b = x*circle[i+1].x+y*circle[i+1].y;
                    Band(p,p,a,b,.122f,.151f,aqua,aqua);
                    Band(p,p,a,b,0,.059f,white,white);
                    Band(p,p,a,b,.059f,.115f,amber,new Color32(255,98,12,0));
                }
                return;
            }

            var air = wind-velocity;
            float speed = Clamp01(velocity.magnitude/68f);
            float beat = .65f*Sin(seconds*33+phase)+.35f*Sin(seconds*56-phase);
            float length = scale*(1.51f+.93f*speed+.10f*beat);
            var bend = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(air,axis)*.022f,.8f)*scale;
            var flow = axis*length;
            // Compressions brighten and expand into successive, weaker shock cells.
            // The luminous throat stays fixed. Cross-flow bends the downstream end.
            for (int i = 0; i <= 6; ++i)
            {
                float t = i/6f;
                path[i] = p+flow*t+bend*(t*t);
            }
            widths[0]=.128f; widths[1]=.053f; widths[2]=.116f+.011f*beat;
            widths[3]=.039f; widths[4]=.079f-.009f*beat; widths[5]=.028f; widths[6]=0;
            pigment[0]=white; pigment[1]=white; pigment[2]=aqua;
            pigment[3]=new Color32(197,250,255,239);
            pigment[4]=new Color32(37,174,255,131);
            pigment[5]=new Color32(131,232,255,154);
            pigment[6]=blue;
            var lip = new Color32(255,156,70,217);
            var mantle = new Color32(49,181,255,92);
            var haze = new Color32(30,136,255,57);
            // Alpha-blended, double-sided mesh. Refract the background before
            // painting the hot centre, so the heat never erases the flame.
            for (int i = 0; i < Spokes; ++i)
            {
                Vector3 a = x*circle[i].x+y*circle[i].y;
                Vector3 b = x*circle[i+1].x+y*circle[i+1].y;
                Band(p,path[2],a,b,.18f,.25f,haze,haze,true);
                Band(path[2],path[6]+flow*.23f+bend*.35f,a,b,.25f,.33f,haze,blue,true);
                Band(p,path[2],a,b,.155f,.18f,lip,mantle);
                Band(path[2],path[6],a,b,.18f,.025f,mantle,blue);
            }
            var flash = path[1]+flow*(.074f+.043f*beat);
            Band(p,flash,x,-x,.197f,0,amber,blue);
            Band(p,flash,y,-y,.197f,0,amber,blue);
            for (int i = 0; i < Spokes; ++i)
            {
                Vector3 a = x*circle[i].x+y*circle[i].y;
                Vector3 b = x*circle[i+1].x+y*circle[i+1].y;
                Band(p,p,a,b,0,.15f,white,aqua);
                for (int j = 0; j < 6; ++j)
                    Band(path[j],path[j+1],a,b,widths[j],widths[j+1],pigment[j],pigment[j+1]);
            }

            // Thin helical edges rotate around the nozzle's own frame, including
            // during a barrel roll. Stagger the ends to break the circular outline.
            for (int strand = 0; strand < 3; ++strand)
            {
                float angle = phase+strand*2*PI/3-seconds*16;
                var radial = x*Cos(angle)+y*Sin(angle);
                var start = p+radial*.131f;
                var offset = Vector3.Cross(axis,radial)*.018f;
                var tint = new Color32(92,227,255,144);
                for (int j = 1; j <= 6; ++j)
                {
                    angle += .73f;
                    radial = x*Cos(angle)+y*Sin(angle);
                    var end = path[j]+radial*(.143f+.043f*Sin(angle)-.009f*j);
                    var edge = Vector3.Cross(axis,radial)*(.003f*(6-j));
                    var next = new Color32(33,177,255,(byte)(24*(6-j)));
                    Quad(start+offset,start-offset,end-edge,end+edge,tint,next,false);
                    start = end;
                    offset = edge;
                    tint = next;
                }
            }
            for (int i = 0; i < steps; ++i)
            {
                // Backtrack the outlet when several fixed ticks share one frame.
                float age = i*DriveSimulation.TickDelta;
                var origin = p-velocity*age;
                Emit(origin,axis,x,y,velocity,air,scale,seconds-age,phase);
                bool pair = scale == PackScale ? Sin((seconds-age)*107f+phase)>.05f : speed>.51f;
                if (pair) Emit(origin,axis,x,y,velocity,air,scale,seconds-age,phase+PI);
            }
        }

        void Emit(Vector3 p,Vector3 axis,Vector3 x,Vector3 y,Vector3 velocity,Vector3 air,
            float scale,float born,float phase)
        {
            // Hot flecks shear from the pack at different speeds. Short,
            // wide coals and fine streaks share the nozzle's launch frame.
            bool pilot = scale == PackScale;
            float scatter = pilot ? Sin(phase*1.81f+born*187f) : 0;
            float angle = born*144f+phase+scatter;
            var side = x*Cos(angle)+y*Sin(angle);
            float pulse = Sin(born*52f+phase);
            float flow = pilot ? 16f+2.6f*pulse+1.9f*scatter : (16f+5f*pulse)*scale;
            var jet = axis*flow+side*(2.9f+1.7f*Sin(angle*1.47f));
            // Store the launch frame in world space. Old sparks keep going when
            // the driver cuts thrust, turns, or loses the engine.
            embers[cursor] = new Ember {
                Origin = p+side*.121f, Velocity = velocity+jet, Ejection = jet,
                Drag = (air-jet)*(pilot ? 3.7f : 5f)+Vector3.down*11f, Side = side, Born = born,
                Life = pilot ? .18f+.023f*Cos(angle*.76f) : .089f+.022f*Cos(angle*.76f),
                Width = pilot ? .058f+.014f*pulse-.012f*scatter : .014f+.006f*pulse,
                Span = pilot ? .009f+.006f*scatter : .009f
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
                var streak = (e.Ejection+e.Drag*t)*e.Span;
                var tail = head-streak;
                var across = Vector3.Cross(streak.normalized,e.Side);
                float width = e.Width*fade;
                var glow = new Color32(255,182,65,(byte)(245*fade));
                var ash = new Color32(255,61,9,0);
                Band(head,tail,e.Side,-e.Side,width,0,glow,ash);
                Band(head,tail,across,-across,width,0,glow,ash);
            }
        }

        void Band(Vector3 from,Vector3 to,Vector3 a,Vector3 b,float r,float s,Color32 start,Color32 end,
            bool distort = false)
        {
            Quad(from+a*r,from+b*r,to+b*s,to+a*s,start,end,distort);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 start,Color32 end,bool distort)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            tones.Add(start); tones.Add(start); tones.Add(end); tones.Add(end);
            var uv = distort ? Vector2.right : Vector2.zero;
            heat.Add(uv); heat.Add(uv); heat.Add(uv); heat.Add(uv);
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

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
        const int Ports = 20, Spokes = 20;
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
            var body = sim.OnFoot ? sim.Diver : sim.Active.Body;
            if (Visible && sim.Flying && sim.OnFoot)
            {
                var wind = world.Wind(pack.position,seconds)-body.Velocity;
                for (int side = -1; side <= 1; side += 2)
                    Nozzle(Outlet(side),-pack.up,wind,.552f,true,seconds);
            }
            foreach (var ride in sim.Rides)
            {
                if (!ride.Root || (ride.Body.Position-body.Position).sqrMagnitude > 90*90) continue;
                if (ride.Design != GarageDesigns.Keel && !ride.Motion.Boosting) continue;
                var wind = world.Wind(ride.Body.Position,seconds)-ride.Body.Velocity;
                foreach (var part in ride.Parts)
                {
                    if (part.Health <= 0 || !GarageDesigns.IsJet(part.Type)) continue;
                    bool on = part.Type == GarageDesigns.Bell ? ride.Motion.Jumping :
                        ride.Motion.Boosting && !ride.Motion.Jumping;
                    Vector3 axis = -ride.Root.TransformDirection(GarageDesigns.ThrustAxis(part));
                    Vector3 p = ride.Root.TransformPoint(GarageDesigns.Nozzle(part));
                    Nozzle(p+axis*.009f,axis,wind,1,on,seconds);
                    if (count == Ports) break;
                }
                if (count == Ports) break;
            }
            mesh.Clear();
            if (points.Count == 0) return;
            mesh.SetVertices(points);
            mesh.SetColors(tones);
            mesh.SetUVs(0,heat);
            mesh.SetTriangles(faces,0);
        }

        void Nozzle(Vector3 p,Vector3 axis,Vector3 wind,float scale,bool firing,float seconds)
        {
            float pulse = seconds*29+count++*3.1f;
            Vector3 x = Vector3.Cross(axis,Abs(axis.y)>.87f ? Vector3.right : Vector3.up).normalized*scale;
            Vector3 y = Vector3.Cross(axis,x);
            Vector3 flow = axis*((.75f+scale*.25f)*(.95f+.07f*Sin(pulse)));
            Vector3 drift = Vector3.ClampMagnitude(wind*.024f,.32f);
            var white = new Color32(255,245,167,255);
            var aqua = new Color32(74,250,255,245);
            var orange = new Color32(255,108,16,146);
            var blue = new Color32(22,132,246,0);
            Vector3 tip = p+flow*.83f+drift*.42f;
            for (int i = 0; i < Spokes; ++i)
            {
                Vector3 a = x*circle[i].x+y*circle[i].y;
                Vector3 b = x*circle[i+1].x+y*circle[i+1].y;
                Band(p,p,a,b,.122f,.151f,aqua,aqua);
                Band(p,p,a,b,0,.059f,white,white);
                Band(p,p,a,b,.059f,.115f,orange,new Color32(255,98,12,0));
                if (!firing) continue;
                var knot = p+flow*.21f+drift*.05f;
                Band(p,knot,a,b,.098f,.065f,white,white);
                Band(knot,tip,a,b,.065f,.011f,white,aqua);
                Band(p,knot,a,b,.134f,.168f,aqua,new Color32(31,207,255,107));
                Band(knot,tip+flow*.32f,a,b,.168f,.248f,new Color32(85,211,246,91),blue,true);
                float t = Repeat(seconds*(2.8f+.37f*Cos(i))+i*.393f+count*.261f,1);
                Vector3 streak = p+flow*(.13f+t*1.48f)+drift*t*t+a*(.112f+.41f*t);
                float width = .013f+.014f*(.5f+.5f*Cos(i));
                Vector3 tail = streak+flow*(.05f+.12f*Abs(Sin(i+seconds*6)));
                Band(streak,tail,a,-a,width,width*.35f,white,orange);
                var across = Vector3.Cross(axis,a);
                Band(streak,tail,across,-across,width,width*.35f,white,orange);
            }
        }

        void Band(Vector3 from,Vector3 to,Vector3 a,Vector3 b,float r,float s,Color32 start,Color32 end,
            bool distort = false)
        {
            int k = points.Count;
            points.Add(from+a*r);
            points.Add(from+b*r);
            points.Add(to+b*s);
            points.Add(to+a*s);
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

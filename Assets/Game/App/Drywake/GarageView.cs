using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;
using static Game.App.Drywake.GarageDesigns;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§4.2, 5.1. Each removable device owns its trim. Links span two moving endpoints.</summary>
    internal sealed class GarageView
    {
        sealed class Suspension
        {
            internal Transform Wheel, Coil, Link;
            internal float Scale;
        }

        readonly int design;
        readonly Transform root;
        readonly ModelLibrary art;
        readonly Dictionary<Fitting, Suspension> springs = new Dictionary<Fitting, Suspension>();
        readonly Dictionary<Fitting, Transform> controls = new Dictionary<Fitting, Transform>();
        readonly Dictionary<Fitting, Transform> flames = new Dictionary<Fitting, Transform>();
        readonly Dictionary<Fitting, Transform> gauges = new Dictionary<Fitting, Transform>();
        readonly Dictionary<Fitting,Transform> guards = new Dictionary<Fitting,Transform>();
        Transform screen;
        int uprights;

        internal GarageView(int design, Transform root, ModelLibrary art)
        {
            this.design = design;
            this.root = root;
            this.art = art;
        }

        internal string Model(Fitting part)
        {
            var p=part.Center;
            if (design==Keel)
            {
                if (Mathf.Abs(p.x)==1.25f && p.y==1.875f)
                {
                    if (part.Type==2) return "keelGuard";
                    if (part.Type==11) return "keelTruss";
                }
                if (part.Type==1 && p.y==2.375f && Mathf.Abs(p.x)==.75f) return "keelRoof";
                if (part.Type==9 && p.y==1.875f && Mathf.Abs(p.x)==.875f) return "keelJoint";
            }
            return part.Type.ToString();
        }

        internal void Add(Fitting part, Transform model)
        {
            var p = part.Center;
            if (IsWheel(part.Type))
            {
                float sign = p.x < 0 ? -1 : 1;
                bool centreline = Mathf.Abs(p.x) < .1f;
                float scale = part.Type == Bogie ? 2.54f : part.Type == Blade ? .72f : 1f;
                Vector3 anchor = p + new Vector3(-sign * .44f, .69f, .22f) * scale;
                Vector3 inner = p - Vector3.right * (sign * .61f * scale);
                if (centreline)
                {
                    anchor = new Vector3(.19f, 1.29f, p.z > 0 ? .52f : .14f);
                    inner = new Vector3(-.19f, p.z > 0 ? 1.29f : .48f, anchor.z);
                }
                model.localScale = new Vector3(sign, 1, 1);
                springs.Add(part, new Suspension
                {
                    Wheel = model, Coil = art.Show("coil", root, anchor),
                    Link = art.Show(centreline && p.z > 0 ? "coil" : "strut", root, inner),
                    Scale = scale
                });
                return;
            }
            if (IsJet(part.Type))
            {
                var flame = art.Show("flare", model, part.Type == Bell ? Vector3.down * .5f :
                    Vector3.back * (part.Type == Jet ? .375f : .5f));
                if (part.Type == Bell)
                {
                    flame.localRotation = Quaternion.Euler(-90, 0, 0);
                    gauges.Add(part, art.Show("charge", model, new Vector3(0, .39f, -.31f)));
                }
                flame.gameObject.SetActive(false);
                flames.Add(part, flame);
                return;
            }
            if (part.Structural)
            {
                if (design==Keel && (part.Type==2 || part.Type==11) &&
                    Mathf.Abs(p.x)==1.25f && p.y==1.875f) guards.Add(part,model);
                AddTrim(part, model);
                return;
            }
            if (design == Breakwater && part.Type == Locker && p.y > 6f)
            {
                var flues = art.Show("stacks", model, Vector3.up * .345f);
                flues.localScale = new Vector3(1.09f, 1.97f, 1.12f);
            }
            if (!IsSeat(part.Type) || !Driver(part)) return;
            bool bars = Saddle(part);
            Vector3 grip = Quaternion.Inverse(Orientation(part)) * (Controls(part) - p);
            controls.Add(part, art.Show(bars ? "bars" : "tiller", model, grip));
            art.Show("pod", model, grip);
            if (bars) art.Show("gearbox", model, new Vector3(0, -.36f, .21f));
            if (part.Turn != 0) return;
            float width = design == Kite ? .43f : design == Spar ? .64f : design == Breakwater ? 1.96f : .79f;
            if (!bars && design != Keel)
                for (int sign = -1; sign <= 1; sign += 2)
                    art.Show("hoop", model, new Vector3(sign * width, p.y - .21f, p.z) - p);
        }

        // Centre of the forward face of the actual mounting plate in each plan.
        // The seat, light and exhaust all have independent lifetimes.
        static Vector3 Head(int index) => index switch
        {
            Keel => new Vector3(.69f, 1.138f, 2.25f),
            Spar => new Vector3(.523f, .875f, 2.75f),
            Mantle => new Vector3(.486f, 1.125f, 3.25f),
            Ballast => new Vector3(.625f, 1.125f, 3.75f),
            Kite => new Vector3(.25f, 1.375f, 2.25f),
            Splinter => new Vector3(0, .605f, 1.5f),
            Needle => new Vector3(0, 1.375f, 1f),
            Vandal => new Vector3(0, 1.35f, 1.5f),
            Undertow => new Vector3(.5f, 1.356f, 2.75f),
            _ => new Vector3(1.75f, 4.125f, 11.5f)
        };

        static int3 CellAt(Vector3 p) => (int3)math.floor((float3)p / VoxelShape.Cell);

        bool IsKeelUpright(Fitting part) => design == Keel && part.Type == 4 &&
            Mathf.Abs(part.Center.x) == .875f && part.Center.y == 1.125f && part.Center.z == .5f;

        void AddTrim(Fitting part, Transform model)
        {
            void Attach(string key, Vector3 position, Vector3 inward)
            {
                if (!part.Contains(CellAt(position + inward * .035f))) return;
                var inverse = Quaternion.Inverse(Orientation(part));
                var trim = art.Show(key, model, inverse * (position - part.Center));
                trim.localRotation = inverse;
            }
            var front = Head(design);
            var rear = design switch
            {
                Keel => new Vector3(.75f, 1.32f, -2.5f),
                Spar => new Vector3(.75f, .75f, -2.25f),
                Mantle => new Vector3(1.25f, 1.82f, -3f),
                Ballast => new Vector3(.75f, 1.875f, -2.75f),
                Kite => new Vector3(.25f, 1.34f, -1.75f),
                Splinter => new Vector3(.50f, 1.375f, -1.5f),
                Needle => new Vector3(0, 1.375f, -1f),
                Vandal => new Vector3(.5f, 1.375f, -1.75f),
                Undertow => new Vector3(.5f, 1.125f, -2f),
                _ => new Vector3(1.625f, 4.125f, -10.5f)
            };
            for (int sign = 1; sign >= -1; sign -= 2)
            {
                if (sign > 0 || front.x != 0) Attach("lamp", front, Vector3.back);
                if (sign > 0 || rear.x != 0) Attach("tail", rear, Vector3.forward);
                front.x = -front.x;
                rear.x = -rear.x;
            }
            if (IsKeelUpright(part))
            {
                var point = new Vector3(Mathf.Sign(part.Center.x) * .79f, 1.29f, .125f);
                var inverse = Quaternion.Inverse(Orientation(part));
                var hoop = art.Show("hoop", model, inverse * (point - part.Center));
                hoop.localRotation = inverse;
                // A single sheet bridges the two independent frame posts.
                if (++uprights == 2 && !screen)
                    screen = art.Show("screen", root, new Vector3(0, 1.86f, .80f));
            }
            if (design == Keel && part.Type == 2 && Mathf.Abs(part.Center.x) == 1.25f &&
                part.Center.y == 1.875f && part.Center.z == 2.125f)
            {
                var lip = art.Show("guardLip", model, Vector3.zero, part.Paint);
                lip.localRotation = Quaternion.Inverse(Orientation(part));
            }
            if (design == Keel)
            {
                // Each embellishment belongs to an actual cell. It disappears with the plate.
                Attach("bonnet", new Vector3(0,1.25f,1.65f), Vector3.down);
                Attach("radiator", new Vector3(0,1.25f,-1.5f), Vector3.down);
                Attach("intake", new Vector3(0, .875f, 2.75f), Vector3.back);
                for (int side = -1; side <= 1; side += 2)
                {
                    Attach("recovery", new Vector3(side*.57f,.875f,2.75f), Vector3.back);
                    Attach("hoses", new Vector3(side,1.25f,.5f), Vector3.left*side);
                    Attach("snorkels", new Vector3(side,1.25f,-.52f), Vector3.left*side);
                }
            }
            if (design == Spar)
                Attach("winch", new Vector3(0, 1.093f, 2.5f), Vector3.back);
            if (design == Breakwater)
            {
                Attach("apron", new Vector3(0,2.625f,-10.5f), Vector3.forward);
                Attach("hatch", new Vector3(0, 5.5f, -10.5f), Vector3.forward);
                var p = part.Center;
                if (p.z < -10 && part.Type == 2 && Mathf.Abs(p.x) > 2f && p.y == 5.375f)
                {
                    var vents = art.Show("vents", model, Vector3.back * .25f);
                    vents.localScale = new Vector3(Mathf.Sign(p.x), 1, 1);
                }
                if (p.z == -10 && part.Type == 5 && p.y == 2.375f && Mathf.Abs(p.x) == 1.5f)
                    art.Show("chevron", model, Vector3.back * .51f);
                if (p.z < -10 && p.y == 6.625f && part.Type == 2)
                {
                    var running = art.Show("lamp", model, new Vector3(0, .135f, -.24f));
                    running.localRotation = Quaternion.Euler(0, 180, 0);
                }
                if (Mathf.Abs(p.x) == 2.25f && part.Type == 12 && p.y == 6f && p.z < 0)
                    art.Show("pipes", model, new Vector3(Mathf.Sign(p.x) * .38f, -.44f, 0));
            }
            if (design == Mantle && part.Type == 3 && Mathf.Abs(part.Center.x) > 1f)
            {
                var slats = art.Show("louvres", model, Vector3.up * .115f);
                slats.localRotation = Quaternion.Euler(17f, 0, 0);
            }
        }

        internal static void RoadLights(MotorPool ride)
        {
            Vector4 source = Vector4.zero, direction = Vector4.zero;
            if (ride != null && ride.Root)
            {
                Vector3 right = Head(ride.Design), left = right;
                left.x = -right.x;
                bool a = ride.At(CellAt(right + Vector3.back * .035f))?.Structural == true;
                bool b = ride.At(CellAt(left + Vector3.back * .035f))?.Structural == true;
                Vector3 origin = ride.Root.TransformPoint(a && b ? (right + left) * .5f : a ? right : left);
                Vector3 aim = ride.Root.forward;
                source = new Vector4(origin.x, origin.y, origin.z, a && b ? 1f : a || b ? .56f : 0f);
                direction = new Vector4(aim.x, aim.y, aim.z, a && b ? right.x : 0f);
            }
            Shader.SetGlobalVector("_RoadBeam", source);
            Shader.SetGlobalVector("_RoadAim", direction);
        }

        internal void Remove(Fitting part)
        {
            if (IsKeelUpright(part))
            {
                --uprights;
                if (screen) screen.gameObject.SetActive(false);
            }
            if (springs.TryGetValue(part, out var spring))
            {
                Object.Destroy(spring.Coil.gameObject);
                Object.Destroy(spring.Link.gameObject);
                springs.Remove(part);
            }
            guards.Remove(part);
            controls.Remove(part);
            flames.Remove(part);
            gauges.Remove(part);
        }

        static void Link(Transform link, Vector3 end, float scale)
        {
            var v = end - link.localPosition;
            link.localRotation = Quaternion.FromToRotation(Vector3.up, v);
            link.localScale = new Vector3(scale, v.magnitude, scale);
        }

        // Both gloves and the control mesh turn around the grip's local axis.
        internal static Quaternion SteeringRotation(Fitting seat, float steer) =>
            Saddle(seat) ? Quaternion.Euler(0, steer * 18f, 0) :
            Quaternion.AngleAxis(steer * 36f, new Vector3(0, .55f, -1));

        internal void Pose(DriveSuspension motion, float blend, bool cockpit = false)
        {
            if (screen)
            {
                bool visible = uprights == 2 && !cockpit;
                if (screen.gameObject.activeSelf != visible) screen.gameObject.SetActive(visible);
            }
            foreach (var c in motion.Contacts)
            {
                if (!springs.TryGetValue(c.Part, out var s)) continue;
                float spin = Mathf.LerpAngle(c.PreviousSpin, c.Spin, blend);
                float steer = Mathf.Lerp(c.PreviousSteer, c.Steer, blend);
                var hub = c.Part.Center + c.Mount.Axis * Mathf.Lerp(c.PreviousTravel, c.Travel, blend);
                s.Wheel.localPosition = hub;
                s.Wheel.localRotation = Orientation(c.Part) * Quaternion.Euler(spin, steer, 0);
                var offset = Mathf.Abs(hub.x) < .1f ? Vector3.right * .23f : Vector3.zero;
                Link(s.Coil, hub + offset, s.Scale);
                Link(s.Link, hub - offset, s.Scale);
            }
            // The outer rolled lip follows the last part of the tyre stroke.
            // Recompute from the mount each frame, including when a wheel is lost.
            foreach (var guard in guards)
            {
                Vector3 anchor=guard.Key.Center;
                foreach (var contact in motion.Contacts)
                {
                    if (Mathf.Abs(anchor.x-contact.Mount.Hub.x)>.25f ||
                        Mathf.Abs(anchor.z-contact.Mount.Hub.z)>.75f) continue;
                    anchor.y+=Mathf.Max(0,Mathf.Lerp(contact.PreviousTravel,contact.Travel,blend)-.10f);
                    break;
                }
                guard.Value.localPosition=anchor;
            }
            foreach (var entry in controls)
                entry.Value.localRotation = SteeringRotation(entry.Key, motion.Steer);
            foreach (var entry in flames)
            {
                bool on = entry.Key.Type == Bell ? motion.Jumping : motion.Boosting && !motion.Jumping;
                if (entry.Value.gameObject.activeSelf != on) entry.Value.gameObject.SetActive(on);
            }
            foreach (var entry in gauges)
                entry.Value.localScale = new Vector3(motion.Boost * 2.7f, 1, 1);
        }
    }
}

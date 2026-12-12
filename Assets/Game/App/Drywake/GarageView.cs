using System.Collections.Generic;
using UnityEngine;
using static Game.App.Drywake.GarageDesigns;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§4.2, 5.1. Each removable device owns its trim. Links span two moving endpoints.</summary>
    internal sealed class GarageView
    {
        sealed class Suspension
        {
            internal Transform Wheel, Coil, Link;
            internal Vector3 Upper, Inner;
            internal float Scale;
        }

        readonly int design;
        readonly Transform root;
        readonly ModelLibrary art;
        readonly Dictionary<Fitting, Suspension> springs = new Dictionary<Fitting, Suspension>();
        readonly Dictionary<Fitting, Transform> controls = new Dictionary<Fitting, Transform>();
        readonly Dictionary<Fitting, Transform> flames = new Dictionary<Fitting, Transform>();
        readonly Dictionary<Fitting, Transform> gauges = new Dictionary<Fitting, Transform>();

        internal GarageView(int design, Transform root, ModelLibrary art)
        {
            this.design = design;
            this.root = root;
            this.art = art;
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
                    Upper = anchor, Inner = inner, Scale = scale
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
            if (!IsSeat(part.Type) || !Driver(part)) return;
            bool bars = Saddle(part);
            Vector3 grip = Quaternion.Inverse(Orientation(part)) * (Controls(part) - p);
            controls.Add(part, art.Show(bars ? "bars" : "tiller", model, grip));
            art.Show("pod", model, grip);
            if (bars) art.Show("gearbox", model, new Vector3(0, -.36f, .21f));
            if (part.Turn != 0) return;
            float width = design == Kite ? .43f : design == Spar ? .64f : design == Breakwater ? 1.96f : .79f;
            float front = design switch
            {
                Keel => 2.77f, Spar => 2.79f, Mantle => 3.28f, Ballast => 3.78f, Kite => 2.29f,
                Splinter => 1.55f, Needle => 1.03f, Vandal => 1.53f, Undertow => 2.78f, _ => 11.57f
            };
            float height = design switch
            {
                Breakwater => 4.53f, Ballast or Undertow => 1.65f,
                Needle or Vandal => 1.4f, Splinter => 1.15f, _ => 1.19f
            };
            if (bars) art.Show("lamp", model, new Vector3(0, height, front) - p);
            else
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    art.Show("hoop", model, new Vector3(sign * width, p.y - .21f, p.z) - p);
                    art.Show("lamp", model, new Vector3(sign * width, height, front) - p);
                }
            }
            if (design == Spar) art.Show("winch", model, new Vector3(0, .98f, 2.6f) - p);
        }

        internal void Remove(Fitting part)
        {
            if (springs.TryGetValue(part, out var spring))
            {
                Object.Destroy(spring.Coil.gameObject);
                Object.Destroy(spring.Link.gameObject);
                springs.Remove(part);
            }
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

        internal void Pose(DriveSuspension motion, float blend)
        {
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
            foreach (var entry in controls)
                entry.Value.localRotation = Saddle(entry.Key) ? Quaternion.Euler(0, motion.Steer * 16, 0) :
                    Quaternion.AngleAxis(-motion.Steer * 55f, new Vector3(0, .55f, -1));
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

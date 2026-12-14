using System.Collections.Generic;
using Game.Core;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Extensions;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §6. A sample at the tyre patch, relative to the supporting surface.</summary>
    internal sealed class WheelContact
    {
        internal readonly SupportMount Mount;
        internal Fitting Part => Mount.Part;
        internal float Radius => Mount.Radius;
        internal float Width => Mount.Width;
        internal bool Powered => Mount.Powered;
        internal bool Hover => Mount.Hover;
        internal bool Grounded, OnVehicle;
        internal float Load, Slip, Travel, Spin, Steer, Impact, TravelRate;
        internal float PreviousTravel, PreviousSpin, PreviousSteer;
        internal Vector3 Point, Normal, Velocity;
        internal GroundSurface Surface;
        internal ulong Support;
        internal uint Revision;
        internal float SupportedMass, SpinRate;
        internal WheelContact(SupportMount mount) { Mount = mount; }
    }

    /// <summary>SPEC-94 §5.1. One fixed-step force calculation per independent rigid body.
    /// Body positions are grid origins, linear velocities are measured at the centre of mass.
    /// Solve every fitting against the same incoming motion before integrating the impulses.</summary>
    internal sealed class DriveSuspension
    {
        const float Dt = SimTime.FixedTimestep, Gravity = 19.1f;
        readonly int design;
        internal readonly Hydrostat Water=new Hydrostat();
        readonly List<SupportMount> mounts = new List<SupportMount>();
        readonly List<Fitting> jets = new List<Fitting>();
        readonly List<Vector3> hull = new List<Vector3>();
        internal readonly List<WheelContact> Contacts = new List<WheelContact>();
        VoxelShape shape;
        float referenceMass, supportedMass, throttle, boostPulse, slide;
        Vector3 stockCentre, axleCentre;
        float axleVariance;
        int stockJets, stockJumpJets, stockSupports;
        bool hasJumpJet,hasJet;
        float jumpCharge=1,jetCharge=1;
        internal bool HasThrust => hasJumpJet || hasJet;
        internal float Boost => hasJumpJet ? jumpCharge : jetCharge;
        internal float JetCharge => jetCharge;
        internal bool Mixed => hasJumpJet && hasJet;
        bool boostHeld, hadDriver;
        int parkedSupports;
        Vector2 carried;
        float sideTime, rollAssist;
        int controlledAxes;
        internal float Speed, Steer, Slip, AirTime, LastJump, Impact;
        internal bool Grounded, Boosting;
        internal Vector3 ImpactPoint, ImpactNormal;
        internal bool Jumping => boostPulse > 0;
        bool Bike => design is GarageDesigns.Needle or GarageDesigns.Vandal;

        internal DriveSuspension(int design) { this.design = design; }

        internal void Refit(List<Fitting> parts, VoxelShape current)
        {
            shape = current;
            Water.Refit(parts);
            GarageDesigns.ReadSupports(design, parts, mounts);
            jets.Clear();
            hasJumpJet = hasJet = false;
            foreach (var p in parts)
            {
                if (p.Health <= 0 || !GarageDesigns.IsJet(p.Type)) continue;
                hasJumpJet |= p.Type == GarageDesigns.JumpJet;
                hasJet |= p.Type != GarageDesigns.JumpJet;
                jets.Add(p);
            }
            // Keep factory spring ratings and drive torque after a refit. Moving or
            // removing a device must not silently move its load onto another mount.
            if (referenceMass <= 0 && current.Mass > 0)
            {
                referenceMass = current.Mass;
                stockCentre = current.Centre;
                foreach (var jet in jets)
                {
                    if (jet.Type == GarageDesigns.JumpJet) stockJumpJets++;
                    else stockJets++;
                }
                stockJumpJets = Mathf.Max(2, stockJumpJets);
                stockJets = Mathf.Max(1, stockJets);
                stockSupports = mounts.Count;
                supportedMass = referenceMass / Mathf.Max(1, mounts.Count);
                foreach (var m in mounts) axleCentre += m.Hub;
                axleCentre /= Mathf.Max(1, mounts.Count);
                foreach (var m in mounts) axleVariance += math.square(m.Hub.z - axleCentre.z);
                axleVariance /= Mathf.Max(1, mounts.Count);
            }
            var old = Contacts.ToArray();
            Contacts.Clear();
            foreach (var m in mounts)
            {
                var contact = new WheelContact(m);
                foreach (var prior in old)
                    if (prior.Part == m.Part) { contact = prior; break; }
                float bias = (m.Hub.z - axleCentre.z) * (stockCentre.z - axleCentre.z);
                contact.SupportedMass = supportedMass * Mathf.Clamp(1 + bias / Mathf.Max(.1f, axleVariance), .3f, 1.7f);
                Contacts.Add(contact);
            }
            BuildSkids(parts);
        }

        internal void Reset(bool keepCharge)
        {
            Speed = Steer = AirTime = Slip = LastJump = Impact = throttle = boostPulse = 0f;
            // Righting a tipped ride cancels the impulse. It is neither a
            // recharge nor a fresh press of the lift control.
            if (!keepCharge)
            {
                jumpCharge = jetCharge = 1f;
                boostHeld = false;
            }
            controlledAxes = 0;
            hadDriver = false;
            Water.Reset();
            parkedSupports = 0;
            Grounded = Boosting = false;
            carried = Vector2.zero;
            sideTime = rollAssist = 0;
            for (int i = 0; i < Contacts.Count; ++i)
            {
                var c = Contacts[i];
                Contacts[i] = new WheelContact(c.Mount) { SupportedMass = c.SupportedMass };
            }
        }

        internal void Step(DriveBody body, DriveInput input, IGroundWorld world, bool piloted = true, uint tick = 0)
        {
            if (shape == null || shape.Mass <= 0) return;
            Water.Sample(body);
            var mass = shape.DynamicMass;
            quaternion rotation = body.Rotation;
            quaternion principal = math.mul(rotation, mass.InertiaOrientation);
            var velocity = new PhysicsVelocity
            {
                Linear = body.Velocity,
                Angular = math.rotate(math.inverse(principal), body.AngularVelocity)
            };
            var forward = body.Rotation * Vector3.forward;
            var centre = body.Position + body.Rotation * shape.Centre;
            Speed = Vector3.Dot(body.Velocity, forward);
            float command = Mathf.Clamp(input.Throttle, -1f, 1f);
            bool braking = command * Speed < -.25f;
            throttle = braking || command == 0f ? 0f : Mathf.MoveTowards(throttle, command, Dt * 5.8f);
            Steer = Mathf.MoveTowards(Steer, Mathf.Clamp(input.Steer, -1f, 1f), Dt *
                (design == GarageDesigns.Breakwater ? 1.4f : Bike ? 7f : 5.4f));
            float angle = SteeringAngle();
            // Once the tyres break away in a hard turn, sliding friction is
            // lower. Carry world momentum through the turn until they bite again.
            float sideways = Mathf.Abs(Vector3.Dot(body.Velocity, body.Rotation * Vector3.right));
            float spinRate = Mathf.Abs(Vector3.Dot(body.AngularVelocity, body.Rotation * Vector3.up));
            slide = Bike || design == GarageDesigns.Undertow ? 0 :
                Mathf.Clamp01((sideways - Mathf.Abs(Speed) * .36f) * .45f) *
                Mathf.Clamp01(2f * Mathf.Max(Mathf.Abs(Steer), spinRate));
            // Releasing lock while backing out should restore grip immediately.
            // Keep the slide once momentum is already carrying the car broadside.
            if (Speed < 0 && !input.Brake)
            {
                float lockInput = Mathf.InverseLerp(.78f, .97f, Mathf.Abs(input.Steer));
                float broadside = Mathf.InverseLerp(1.1f, 1.6f, sideways / Mathf.Max(.1f, -Speed));
                slide *= Mathf.Max(lockInput, broadside);
            }
            // Arm only at a stopped handoff. A coasting rig slowing at the
            // crest of a hill was already released and must roll back freely.
            bool hold = !piloted && (hadDriver
                ? Grounded && body.Velocity.sqrMagnitude < .75f * .75f && body.AngularVelocity.sqrMagnitude < .35f * .35f
                : parkedSupports > 0 && body.Velocity == Vector3.zero && body.AngularVelocity == Vector3.zero);
            hadDriver = piloted;
            Slip = Impact = 0;
            Grounded = false;
            float rise = 0;
            foreach (var patch in Contacts)
            {
                var force = Contact(patch, body, world, centre, angle, braking, input.Brake, ref rise);
                if (!patch.Grounded) continue;
                Grounded = true;
                Slip = Mathf.Max(Slip, patch.Slip);
                velocity.ApplyImpulse(mass, body.Position, rotation, force * Dt, patch.Point);
                if (patch.OnVehicle && world is DeckSurface deck) deck.React(patch,force*Dt);
            }
            if (Grounded && AirTime > .1f) LastJump = AirTime;
            AirTime = Grounded || Water.Wet ? 0f : AirTime + Dt;
            BoostThrust(input, body, ref velocity);
            // Use this tick's loaded patches, including after a cut wakes a
            // sleeping ride. A collision impulse above zero releases the brake.
            parkedSupports = hold && !Water.Wet && !Boosting ? ParkingSupport() : 0;
            if (parkedSupports > 0)
            {
                Speed = Slip = 0;
                body.Velocity = body.AngularVelocity = Vector3.zero;
                return;
            }
            Vector3 drag = -body.Velocity * ((Grounded ? .0025f : .00052f) * body.Velocity.magnitude);
            velocity.ApplyLinearImpulse(mass, (drag + Vector3.down * Gravity) * (shape.Mass * Dt));
            if (Grounded && Contacts.Count > 1)
                Stabilise(body, principal, ref velocity, input.Brake || braking, piloted);
            if (piloted && !Water.Wet) FlightInput(input, body, principal, ref velocity);
            bool onHull = false;
            // The tyres cannot catch an overturned rig or carry a missing corner.
            // The remaining solid fittings still stop on the underlying layer.
            if (!Grounded || Contacts.Count < stockSupports || (body.Rotation * Vector3.up).y < .92f || rise > 0f)
                onHull = Skids(body, centre, world, ref velocity, ref rise);

            body.Velocity = velocity.Linear;
            body.AngularVelocity = math.rotate(principal, velocity.Angular);
            // Air resistance damps a departing pitch rate. There is no levelling
            // torque or preferred orientation, so a bad takeoff stays a bad one.
            if (!Grounded)
                body.AngularVelocity *= Mathf.Exp(-Dt * .035f * body.Velocity.magnitude);
            if (Bike && Grounded && (input.Brake || braking))
            {
                // A motorcycle has a linked service brake. The rider can still turn
                // under braking, but a small slide no longer grows into a pivot.
                var up=body.Rotation*Vector3.up;
                float yaw=Vector3.Dot(body.AngularVelocity,up);
                float wanted=Steer*Mathf.Clamp(Speed*.073f,-.85f,.85f);
                body.AngularVelocity+=up*(wanted-yaw)*(1f-Mathf.Exp(-Dt*6.8f));
            }
            if(Water.Wet) Water.Apply(body,shape.Mass,input,tick,Dt);
            else SettleSide(body, piloted && (Grounded || onHull));
            float spin = body.AngularVelocity.magnitude;
            if (spin > .00001f)
                rotation = math.normalize(math.mul(quaternion.AxisAngle(body.AngularVelocity / spin, spin * Dt), rotation));
            body.Rotation = rotation;
            body.Position = centre + body.Velocity * Dt - body.Rotation * shape.Centre +
                Vector3.up * Mathf.Min(.6f, rise * .67f);
            forward = body.Rotation * Vector3.forward;
            body.Yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            Speed = Vector3.Dot(body.Velocity, forward);
        }

        int ParkingSupport()
        {
            int loaded = 0;
            var normal = Vector3.zero;
            bool front = false, back = false, left = false, right = false;
            foreach (var c in Contacts)
            {
                if (!c.Grounded) continue;
                if (c.OnVehicle || parkedSupports > 0 && c.Travel < c.PreviousTravel - .05f) return 0;
                var arm = c.Mount.Hub - axleCentre;
                front |= arm.z > 0;
                back |= arm.z < 0;
                left |= arm.x < 0;
                right |= arm.x > 0;
                normal += c.Normal;
                loaded++;
            }
            // Both axles must be supported. A bike balances on its two
            // centreline tyres. A wider ride also needs both sides.
            if (!front || !back || !Bike && (!left || !right || loaded < 3)) return 0;
            if (loaded < parkedSupports) return 0;
            const float limit = .642788f; // cos(50 degrees), rounded up to exclude the boundary
            return normal.normalized.y > limit ? loaded : 0;
        }

        float SteeringAngle()
        {
            float low = design switch
            {
                GarageDesigns.Spar => 42, GarageDesigns.Needle => 39, GarageDesigns.Vandal => 38,
                GarageDesigns.Breakwater => 44, GarageDesigns.Undertow => 37, _ => 39
            };
            float scale = design switch
            {
                GarageDesigns.Breakwater => 23f, GarageDesigns.Needle => 11.6f,
                GarageDesigns.Spar => 12.5f, GarageDesigns.Vandal => 13.5f,
                GarageDesigns.Kite => 11.3f, GarageDesigns.Splinter => 13.5f,
                GarageDesigns.Mantle => 13.5f, _ => 13.8f
            };
            // Reverse lock can throw the nose around a rolling rear axle.
            float reverse = 1f + (Bike ? -.16f : .25f) * Mathf.Clamp01(-Speed / 8f);
            return Steer * low * reverse / (1f + math.square(Speed / scale));
        }

        Vector3 Contact(WheelContact c, DriveBody body, IGroundWorld world, Vector3 centre, float angle,
            bool brake, bool handbrake, ref float rise)
        {
            bool previous = c.Grounded;
            c.PreviousTravel = c.Travel;
            c.PreviousSpin = c.Spin;
            c.PreviousSteer = c.Steer;
            c.SpinRate = Mathf.MoveTowards(c.SpinRate, 0f, 165f * Dt);
            c.Spin = Mathf.Repeat(c.Spin + c.SpinRate * Dt, 360f);
            c.Grounded = c.OnVehicle = false;
            c.Load = c.Slip = c.Impact = 0f;
            c.Steer = angle * c.Mount.Steering;
            var hub = body.Position + body.Rotation * c.Mount.Hub;
            var axis = body.Rotation * c.Mount.Axis;
            Vector3 heading = math.rotate(quaternion.AxisAngle(axis, c.Steer * Mathf.Deg2Rad),
                body.Rotation * c.Mount.Forward);
            if (axis.y < .31f || !Sample(world, hub, heading, c, out var ground, out float displacement))
            {
                c.Travel = Mathf.MoveTowards(c.Travel, -c.Mount.Droop, 5f * Dt);
                c.TravelRate = (c.Travel - c.PreviousTravel) / Dt;
                return Vector3.zero;
            }

            c.Travel = Mathf.Clamp(displacement, -c.Mount.Droop, c.Mount.Bump);
            c.TravelRate = (c.Travel - c.PreviousTravel) / Dt;
            c.Point = ground.Point;
            c.Normal = ground.Normal;
            c.Surface = ground.Surface;
            c.Support = ground.Support;
            c.OnVehicle = ground.Vehicle;
            c.Revision = ground.Revision;
            c.Velocity = body.Velocity + Vector3.Cross(body.AngularVelocity, c.Point - centre) - ground.Velocity;
            float closing = -Vector3.Dot(c.Velocity, ground.Normal);
            float spring = c.Hover ? 52 : design switch
            {
                GarageDesigns.Ballast => 88, GarageDesigns.Breakwater => 79,
                GarageDesigns.Mantle => 122, GarageDesigns.Spar => 157, GarageDesigns.Splinter => 243, _ => 146
            };
            float damping = Mathf.Sqrt(spring) * (closing > 0 ? 1.31f : 1.59f);
            float stop = Mathf.Max(0, displacement - c.Mount.Bump);
            // The bump stop can take a short, higher load on a fast landing.
            float peak = c.Hover ? 54f : 236f + Mathf.Clamp(closing - 12f, 0f, 16f) * 23f;
            float support = Mathf.Clamp(Gravity + c.Travel * spring + closing * damping + stop * 480f, 0, peak);
            if (support <= 0) return Vector3.zero;
            c.Load = support / Gravity;
            c.Grounded = true;
            if (!c.Hover) rise = Mathf.Max(rise, stop - .035f);
            if (closing > (previous ? 7f : 2f))
            {
                c.Impact = closing;
                // Dust uses the raw closing speed. The shock reaching a fitting
                // depends on available damper stroke. Direct hull strikes below
                // bypass this isolation, as do impacts on an overturned body.
                float stroke = c.Mount.Bump + c.Mount.Droop;
                float isolation = Mathf.Min(.38f, stroke * .7f);
                RecordImpact(closing * (1f - isolation), c.Point, c.Normal);
            }
            Vector3 longitudinal = Vector3.ProjectOnPlane(heading, ground.Normal).normalized;
            Vector3 lateral = Vector3.Cross(ground.Normal, longitudinal);
            float along = Vector3.Dot(c.Velocity, longitudinal);
            float across = Vector3.Dot(c.Velocity, lateral);
            var tangent = Tyre(c, along, across, brake, handbrake, support);
            return (ground.Normal * support + longitudinal * tangent.x + lateral * tangent.y) * c.SupportedMass;
        }

        bool Sample(IGroundWorld world, Vector3 hub, Vector3 heading, WheelContact c,
            out GroundHit hit, out float displacement)
        {
            // Centre, leading/trailing arcs and tread shoulders. A step raises
            // the tyre progressively. Empty probes never become a height plane.
            Vector3 ahead = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            float reach = c.Hover ? .22f : .57f;
            float arc = c.Hover ? 0 : c.Radius * (1f - Mathf.Sqrt(1f - reach * reach));
            // A rounded bike tyre carries drive through the middle of the tread
            // on shallow banks. A square profile moves the entire traction force
            // to one edge even when the shoulder is only a millimetre higher.
            float crown = Bike && !c.Hover ? c.Radius * .02f : 0f;
            float lift = Mathf.Max(.41f, c.Radius * .55f);
            hit = default;
            displacement = -c.Mount.Droop;
            bool found = false;
            for (int i = 0; i < 5; ++i)
            {
                Vector3 offset = i == 0 ? Vector3.zero : i <= 2 ?
                    ahead * (c.Radius * reach * (i == 1 ? 1 : -1)) : side * (c.Width * (i == 3 ? .33f : -.33f));
                // A pad can push off the water above an intact bed. Check the
                // extra depth first, then enforce the ordinary stroke below.
                // A mined-out patch without a bed never supplies phantom lift.
                float reachDown = lift + c.Radius + c.Mount.Droop + (c.Hover ? Sand.MaxDepth : 0);
                if (!world.Sample(hub + offset + Vector3.up * lift, reachDown, out var h)
                    || h.Normal.y < .31f) continue;
                if (c.Hover && h.Surface == GroundSurface.Brine && h.Point.y <= Sand.WaterLevel)
                {
                    h.Point.y = Sand.WaterLevel;
                    h.Normal = Vector3.up;
                }
                float compression = h.Point.y - hub.y + c.Radius - (i == 0 ? 0f : i <= 2 ? arc : crown);
                if (i==0 && !c.Hover && !h.Vehicle && h.Surface==GroundSurface.Metal &&
                    StairTread(world,ref h,hub,heading,c,out float stroke))
                {
                    hit=h;
                    displacement=stroke;
                    return true;
                }
                if (compression <= displacement) continue;
                found = true;
                hit = h;
                displacement = compression;
            }
            return found;
        }

        // A tyre rolling over a succession of quarter-metre steel risers
        // follows the effective incline. All samples are on committed voxels.
        // A missing tread or tall obstruction immediately falls back to the arcs.
        static bool StairTread(IGroundWorld world,ref GroundHit hit,Vector3 hub,Vector3 heading,
            WheelContact wheel,out float stroke)
        {
            stroke=0;
            Vector3 axis=Mathf.Abs(heading.x)>Mathf.Abs(heading.z) ? Vector3.right : Vector3.forward;
            Vector3 top=hit.Point+Vector3.up*.37f;
            if (!world.Sample(top-axis,.75f,out var a) || !world.Sample(top+axis,.75f,out var b)) return false;
            if (a.Vehicle || b.Vehicle) return false;
            float low=hit.Point.y-a.Point.y, high=b.Point.y-hit.Point.y;
            if (Mathf.Abs(low)>.251f || Mathf.Abs(high)>.251f ||
                Mathf.Abs(low+high)<.24f || low*high<0f) return false;
            if (a.Surface!=GroundSurface.Metal && b.Surface!=GroundSurface.Metal) return false;
            float t=Mathf.Repeat(Vector3.Dot(hub,axis),1f);
            float grade=Mathf.Lerp(low,high,t);
            float correction=.5f*(high*t*t-low*(1-t)*(1-t));
            var normal=(Vector3.up-axis*grade).normalized;
            stroke=hit.Point.y+correction-hub.y+wheel.Radius/normal.y;
            if (stroke<=-wheel.Mount.Droop) return false;
            hit.Point.y+=correction;
            hit.Normal=normal;
            return true;
        }

        Vector2 Tyre(WheelContact c, float along, float across, bool brake, bool handbrake, float support)
        {
            float grip = 1.13f, drag = .71f;
            switch (c.Surface)
            {
                case GroundSurface.Sand:
                    grip = c.Part.Type == GarageDesigns.Flotation ? 1.03f : .81f;
                    drag = c.Part.Type == GarageDesigns.Flotation ? 1.14f : 3.24f;
                    break;
                case GroundSurface.Salt: grip = .92f; drag = .27f; break;
                case GroundSurface.Rock: grip = 1.22f; drag = 1.07f; break;
                case GroundSurface.Brine: grip = .74f; drag = 4.17f + Mathf.Abs(along) * .048f; break;
                case GroundSurface.Metal: grip = 1.02f; drag = .44f; break;
            }
            if (c.Hover) { grip = .86f; drag = c.Surface == GroundSurface.Brine ? .86f : .36f; }
            float motor = design switch
            {
                GarageDesigns.Spar => 16f, GarageDesigns.Mantle => 10f, GarageDesigns.Ballast => 8f,
                GarageDesigns.Splinter => 25f, GarageDesigns.Needle => 27f, GarageDesigns.Vandal => 20.8f,
                GarageDesigns.Undertow => 12f, GarageDesigns.Breakwater => 5.4f, _ => 14f
            };
            float top = design switch
            {
                GarageDesigns.Spar => 54f, GarageDesigns.Mantle => 24f, GarageDesigns.Ballast => 34f,
                GarageDesigns.Splinter => 65f, GarageDesigns.Needle => 47f, GarageDesigns.Vandal => 84f,
                GarageDesigns.Undertow => 56f, GarageDesigns.Breakwater => 27f, _ => 53f
            };
            bool lockRear = handbrake && !Bike && c.Mount.Hub.z < 0f;
            brake |= Bike && handbrake;
            float drive = c.Powered ? throttle * motor * Mathf.Clamp01(1f - math.square(along / (throttle < 0 ? 12f : top))) : 0;
            if (brake || lockRear)
            {
                float braking = Bike ? (c.Powered ? 10f : 17f) : design == GarageDesigns.Ballast ? 9.8f : design == GarageDesigns.Breakwater ? 8f : 22f;
                drive = Mathf.Clamp(-along * 12f, -braking, braking);
            }
            else if (Mathf.Abs(throttle) < .01f)
                drive -= Mathf.Clamp(along * 4f, -1.13f, 1.13f);
            drive -= Mathf.Clamp(along * 4.8f, -drag, drag);
            float stiffness = c.Hover ? 2.1f : 22f / (1f + Mathf.Abs(along) * .031f);
            float scrub = Mathf.Abs(across);
            if (!brake && !lockRear && throttle > 0 && c.Powered)
            {
                // Ease rear drive on full lock. Sharing the traction budget
                // keeps the front tyre loaded as the rider leans into the turn.
                float trim = Bike ? .59f : design == GarageDesigns.Splinter ? .42f : .12f;
                drive *= 1f - Mathf.Abs(Steer) * trim;
            }
            if (!lockRear && !brake && c.Mount.Hub.z < 0f)
            {
                // Wide-open rear-drive sprints need some lateral headroom.
                // Keep a little torque in reserve when the slip angle grows.
                if (design == GarageDesigns.Splinter || design == GarageDesigns.Spar)
                    drive *= 1f - .46f * Mathf.Clamp01(scrub * .93f);
                stiffness *= 1.09f;
            }
            if (lockRear) { grip *= .42f; stiffness *= .22f; }
            if (brake && Bike)
            {
                if (c.Powered) stiffness*=1.35f;
                // Keep cornering authority at the rear as weight transfers onto the fork.
                drive=Mathf.Clamp(drive,-support*.73f,support*.73f);
            }
            float adhesion = grip * support * (1f - .22f * Mathf.Clamp01((scrub - 2f) * .15f));
            adhesion *= 1f - .8f * slide;
            var force = Vector2.ClampMagnitude(new Vector2(drive, -across * stiffness), adhesion);
            float spinSlip = c.Hover ? 0f : (drive - force.x) * .24f;
            c.Slip = Mathf.Sqrt(across * across + spinSlip * spinSlip);
            if (!c.Hover)
            {
                c.SpinRate = (lockRear ? 0f : along + spinSlip) * Mathf.Rad2Deg / c.Radius;
                c.Spin = Mathf.Repeat(c.PreviousSpin + c.SpinRate * Dt, 360f);
            }
            return force;
        }

        void Stabilise(DriveBody body, quaternion principal, ref PhysicsVelocity velocity, bool braking, bool piloted)
        {
            var up = body.Rotation * Vector3.up;
            // A narrow bike's tyre bites as soon as its suspension axis
            // passes the patch cutoff. Let rider balance catch it there.
            if (up.y < .5f && !Bike) return;
            bool trike = design == GarageDesigns.Splinter;
            bool hover = design == GarageDesigns.Undertow;
            int count = 0;
            bool steeringContact = false;
            foreach (var c in Contacts)
            {
                if (!c.Grounded) continue;
                count++;
                steeringContact |= c.Mount.Steering > 0f;
            }
            // Resist unrequested yaw from an uneven landing or bank. Leave
            // room for natural steering and release the assist in a slide.
            if (piloted && !braking && up.y >= .5f)
            {
                float contact = Mathf.Clamp01((float)count / Mathf.Max(1, stockSupports));
                float free = Mathf.Clamp01(Mathf.Abs(Steer) * 2);
                var yawAxis = math.rotate(math.inverse(principal), up);
                float yaw = math.dot(yawAxis, velocity.Angular);
                float damping = hover || trike ? 56f : 22f;
                float cap = Mathf.Min(1.82f, (Bike ? 15f : 19f) / Mathf.Max(Mathf.Abs(Speed), 1));
                if (Speed < 0 && !Bike && !hover) cap += 1.7f * Mathf.Clamp01(-Speed * .24f) * free;
                float delta = (Mathf.Clamp(yaw, -cap, cap) * free - yaw) *
                    (1f - Mathf.Exp(-damping * Dt)) * (1f - slide);
                // A single lightly loaded fork or a drifting hover pad has
                // little steering authority. Assist only while it has contact.
                if ((trike || hover) && steeringContact)
                {
                    float target = Steer * Mathf.Clamp(Speed * .18f, -cap, cap);
                    delta += (target - yaw) * Mathf.Abs(Steer) * (1f - Mathf.Exp(-Dt * 5f)) * (1f - slide);
                }
                velocity.ApplyAngularImpulse(shape.DynamicMass, yawAxis * (float3)shape.Inertia * (delta * contact));
            }

            // The rider leans into a corner. Wider rigs keep the spring roll
            // and receive increasing anti-roll torque near inside wheel lift.
            if (!Bike && !trike && count < 2) return;
            var forward = body.Rotation * Vector3.forward;
            float angle = Mathf.Asin(Mathf.Clamp((body.Rotation * Vector3.right).y, -1, 1));
            float lean = design == GarageDesigns.Needle ? .54f : Bike ? .44f : trike ? .1f : 0;
            float targetRoll = -Steer * Mathf.Clamp01(Mathf.Abs(Speed) / 12f) * lean;
            float rate = Vector3.Dot(body.AngularVelocity, forward);
            float desired = rate + Dt * ((targetRoll - angle) * 92f - rate * 15f);
            var axis = math.rotate(math.inverse(principal), forward);
            float assist = Mathf.Clamp(desired - math.dot(axis, velocity.Angular), -1.8f, 1.8f);
            if (!Bike && !trike)
                assist *= Mathf.Lerp(.18f, .82f, (Mathf.Abs(angle) - .08f) * 5f);
            velocity.ApplyAngularImpulse(shape.DynamicMass, axis * (float3)shape.Inertia * assist);
        }

        // The accelerator and steering also control pitch and roll. A key held
        // across the lip stays a driving command until it is released or reversed.
        // Sample even very short releases, including during the takeoff grace ticks.
        void FlightInput(DriveInput input, DriveBody body, quaternion principal, ref PhysicsVelocity velocity)
        {
            var stick = input.AirControl;
            if (Grounded)
            {
                carried = new Vector2(stick.x, stick.z);
                controlledAxes = 0;
                return;
            }
            if (carried.x * stick.x > 0) stick.x = 0;
            else carried.x = 0;
            if (carried.y * stick.z > 0) stick.z = 0;
            else carried.y = 0;
            if (AirTime <= .05f) return;

            stick = Vector3.ClampMagnitude(stick, 1f);
            var rates = Quaternion.Inverse(body.Rotation) * (Vector3)math.rotate(principal, velocity.Angular);
            float authority = Bike ? 1.17f : design == GarageDesigns.Breakwater ? .24f :
                design == GarageDesigns.Mantle || design == GarageDesigns.Ballast ? .67f : 1f;
            authority *= Mathf.Clamp(referenceMass / shape.Mass, .32f, 1.15f);
            // Quick taps trim a landing. A sustained input builds to a slow
            // rotation, with more roll authority than pitch or yaw.
            var limit = Vector3.Scale(stick, new Vector3(1.12f, .98f, 1.32f)) * authority;
            var delta = Vector3.zero;
            for (int i = 0; i < 3; ++i)
            {
                if (input.Brake) delta[i] = -rates[i] * (1f - Mathf.Exp(-12f * Dt));
                else if (stick[i] != 0)
                {
                    controlledAxes |= 1 << i;
                    delta[i] = Mathf.MoveTowards(rates[i], limit[i], Dt * authority * 5.6f) - rates[i];
                }
                else if ((controlledAxes & (1 << i)) != 0)
                    delta[i] = -rates[i] * (1f - Mathf.Exp(-8.1f * Dt));
                else if (Mathf.Abs(rates[i]) > .38f)
                {
                    // Bleed off fast uncommanded spin from an uneven lip. Keep
                    // normal arc, impact and off-centre thrust, never aim at level.
                    float excess = rates[i] - Mathf.Clamp(rates[i], -.38f, .38f);
                    delta[i] = -excess * (1f - Mathf.Exp(-3.8f * Dt));
                }
            }
            float3 dv = math.rotate(math.inverse(principal), body.Rotation * delta);
            velocity.ApplyAngularImpulse(shape.DynamicMass, dv * (float3)shape.Inertia);
        }

        // A broad side panel can leave the driver balanced on an edge forever.
        // Wait for actual support and a quiet moment. Choose one direction and
        // ease the roll past the balance point, leaving the fall to the contacts.
        void SettleSide(DriveBody body, bool supported)
        {
            float vertical = (body.Rotation * Vector3.up).y;
            float side = (body.Rotation * Vector3.right).y;
            if (!supported || Mathf.Abs(side) < .68f || Mathf.Abs(vertical) > .68f ||
                body.Velocity.sqrMagnitude > 9f || body.AngularVelocity.sqrMagnitude > 5f)
            {
                sideTime = rollAssist = 0;
                return;
            }
            if (rollAssist == 0)
            {
                if (Mathf.Abs(vertical) > .4f || Mathf.Abs(side) < .84f ||
                    body.AngularVelocity.sqrMagnitude > 1f || body.Velocity.sqrMagnitude > 2.25f)
                {
                    sideTime = Mathf.Max(0, sideTime - Dt);
                    return;
                }
                // Narrow bikes rock from corner to corner. One impulse should not
                // reset the whole dwell while the body is still resting on its side.
                sideTime += Dt;
                if (sideTime < .32f) return;
                rollAssist = Mathf.Sign(side) * (vertical < -.13f ? 1 : -1);
            }
            var axle = body.Rotation * Vector3.forward;
            float roll = Vector3.Dot(body.AngularVelocity, axle);
            float target = rollAssist * Mathf.Min(1.12f, (sideTime - .32f) * 3.6f);
            sideTime += Dt;
            if (roll * rollAssist < target * rollAssist)
                body.AngularVelocity += axle * (target - roll);
        }

        void BoostThrust(DriveInput input, DriveBody body, ref PhysicsVelocity velocity)
        {
            boostPulse = Mathf.Max(0, boostPulse - Dt);
            bool demand = input.Boost && !(input.Brake && (Water.Wet || Bike && Grounded));
            bool jump = demand && hasJumpJet && !boostHeld && jumpCharge>=.999f;
            bool jetBurn = demand && hasJet && !jump && !Jumping &&
                (input.Throttle>0 || !Grounded || Water.Wet) && jetCharge>0;
            boostHeld = input.Boost;
            bool fire = jump || jetBurn;
            if (fire)
            {
                foreach (var jet in jets)
                {
                    bool jumpJet = jet.Type == GarageDesigns.JumpJet;
                    if (jumpJet != jump) continue;
                    float impulse = jumpJet ? 11.5f : Dt * (jet.Type == GarageDesigns.Sprint ? 24f : 17f);
                    var axis = body.Rotation * GarageDesigns.ThrustAxis(jet);
                    var mount=jet.Center;
                    // Gimbal a stock forward pair through the vertical balance point
                    // in flight. Off-centre, reversed or missing engines still twist the rig.
                    if (!jumpJet && !Grounded) mount.y=stockCentre.y;
                    velocity.ApplyImpulse(shape.DynamicMass, body.Position, body.Rotation,
                        axis * (impulse * referenceMass / (jumpJet ? stockJumpJets : stockJets)), body.Position + body.Rotation * mount);
                }
                if (jump) boostPulse = .22f;
            }
            Boosting = fire || Jumping;
            jumpCharge=jump ? 0f : Mathf.Min(1f,jumpCharge+.25f*Dt);
            jetCharge=Mathf.Clamp01(jetCharge+(jetBurn ? -.37f : demand ? 0f : .16f)*Dt);
        }

        void RecordImpact(float speed, Vector3 point, Vector3 normal)
        {
            if (speed <= Impact) return;
            Impact = speed;
            ImpactPoint = point;
            ImpactNormal = normal;
        }

        void BuildSkids(List<Fitting> parts)
        {
            hull.Clear();
            // Select real extrema of the surviving chassis, including its roof.
            // Empty space between the rails is not a contact surface.
            for (int i = 0; i < 8; ++i)
            {
                var direction = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -2 : 2, (i & 4) == 0 ? -1 : 1);
                float best = float.NegativeInfinity;
                Vector3 corner = default, side = default;
                float widest = float.NegativeInfinity, sideBest = float.NegativeInfinity;
                foreach (var p in parts)
                {
                    if (p.Health <= 0 || GarageDesigns.IsWheel(p.Type)) continue;
                    var min = p.Min;
                    var max = p.Min + p.Size;
                    var point = new Vector3(direction.x < 0 ? min.x : max.x, direction.y < 0 ? min.y : max.y,
                        direction.z < 0 ? min.z : max.z) * VoxelShape.Cell;
                    float score = Vector3.Dot(direction, point);
                    // A guard or outrigger amidships can touch ground before
                    // any diagonal corner does. Use its actual outside edge.
                    float extent = direction.x * point.x;
                    if (extent > widest || (extent == widest && score > sideBest))
                    {
                        widest = extent;
                        sideBest = score;
                        side = point;
                    }
                    if (score <= best) continue;
                    best = score;
                    corner = point;
                }
                if (best == float.NegativeInfinity) continue;
                if (!hull.Contains(corner)) hull.Add(corner);
                if (!hull.Contains(side)) hull.Add(side);
            }
        }

        bool Skids(DriveBody body, Vector3 centre, IGroundWorld world, ref PhysicsVelocity velocity, ref float rise)
        {
            var mass = shape.DynamicMass;
            quaternion principal = math.mul((quaternion)body.Rotation, mass.InertiaOrientation);
            bool touching = false;
            foreach (var corner in hull)
            {
                Vector3 p = body.Position + body.Rotation * corner;
                // A few centimetres of tolerance keep contact through the bounce
                // between two fixed steps. Only penetrating corners take impulse.
                if (!world.Sample(p + Vector3.up * 1.45f, 1.54f, out var h)) continue;
                touching |= h.Normal.y > .6f;
                if (h.Point.y < p.y) continue;
                rise = Mathf.Max(rise, h.Point.y - p.y);
                var arm = p - centre;
                Vector3 v = (Vector3)velocity.Linear + Vector3.Cross(math.rotate(principal, velocity.Angular), arm) - h.Velocity;
                float closing = -Vector3.Dot(v, h.Normal);
                if (closing <= 0) continue;
                var torque = math.rotate(math.inverse(principal), Vector3.Cross(arm, h.Normal));
                float effectiveMass = 1f / (mass.InverseMass + math.dot(torque * torque, mass.InverseInertia));
                var impulse = h.Normal * closing - Vector3.ClampMagnitude(Vector3.ProjectOnPlane(v, h.Normal), .4f * closing);
                velocity.ApplyImpulse(mass, body.Position, body.Rotation, impulse * effectiveMass, p);
                RecordImpact(closing, p, h.Normal);
            }
            return touching;
        }
    }
}

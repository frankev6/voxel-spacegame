using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class DriveSimulation
    {
        const float HalfTrack = 1.25f;
        const float HalfBase = 1.75f;
        readonly float[] road = new float[4];
        float yawRate, pitchRate, rollRate, pitch, roll, throttle;
        bool freshRoad;

        public readonly float[] WheelTravel = new float[4]; // LF, LR, RF, RR in metres.
        public float WheelSpin { get; private set; }
        public bool Grounded { get; private set; }
        public bool Boosting { get; private set; }
        public float AirTime { get; private set; }
        public float LastJump { get; private set; }
        public float Steer { get; private set; }
        public float Slip { get; private set; }
        public float Speed { get; private set; }

        void ResetCar(Vector3 p, float yaw)
        {
            p.y = world.Height(p.x, p.z);
            Car.Position = p;
            Car.Velocity = Vector3.zero;
            Car.Yaw = Mathf.DeltaAngle(0f, yaw);
            Car.Rotation = Quaternion.Euler(0f, Car.Yaw, 0f);
            yawRate = pitchRate = rollRate = pitch = roll = throttle = 0f;
            Speed = Steer = AirTime = Slip = WheelSpin = LastJump = 0f;
            Grounded = true;
            Boosting = false;
            Boost = 1f;
            freshRoad = true;
        }

        void Drive(DriveInput input)
        {
            var heading = Quaternion.Euler(0f, Car.Yaw, 0f);
            var forward = heading * Vector3.forward;
            var right = heading * Vector3.right;
            var speed = Vector3.Dot(forward, Car.Velocity);
            var sideways = Vector3.Dot(right, Car.Velocity);
            var magnitude = Mathf.Abs(speed);
            var traction = Grounded ? Mathf.Clamp01(world.Wheels * .25f) : 0f;
            var massRatio = Mathf.Clamp(referenceMass / Mathf.Max(1f, world.Mass), .45f, 1.42f);
            var target = Mathf.Clamp(input.Throttle, -1f, 1f);

            throttle = Mathf.Lerp(throttle, target, 9f * TickDelta);
            Steer = Mathf.Lerp(Steer, Mathf.Clamp(input.Steer, -1f, 1f), TickDelta * (input.Steer == 0f ? 9f : 6f));
            var slide = input.Brake && magnitude > 4f;
            var turn = Mathf.Min(magnitude * .112f, 1.58f / (1f + magnitude * .018f));
            var targetRate = Steer * Mathf.Sign(speed) * turn * (slide ? 1.82f : 1f) * Mathf.Rad2Deg;
            yawRate = Mathf.Lerp(yawRate, targetRate, TickDelta * (.28f + 6f * traction));
            Car.Yaw = Mathf.DeltaAngle(0f, Car.Yaw + yawRate * TickDelta);

            var braking = target * speed < -.5f;
            var motor = braking ? 24f : throttle < 0f ? 10f : 13.7f;
            var thrust = (braking ? target : throttle) * motor * massRatio;
            if (input.Brake) thrust -= Mathf.Clamp(speed * 4f, -17f, 17f);
            if (target == 0f && magnitude < 1.5f) thrust -= speed * 4f;
            thrust *= traction;

            var power = Mathf.Clamp(world.Power, 0f, 3f);
            Boosting = input.Boost && target > 0f && Boost > .01f && power > 0f;
            Boost = Mathf.Clamp01(Boost + TickDelta * (Boosting ? -.29f : input.Boost ? 0f : .134f));
            var jet = Boosting ? 17f * power * massRatio : 0f;
            var drag = speed * (.033f + .0064f * magnitude) + Mathf.Min(0f, speed + 10f) * 2f;
            var push = thrust + jet - drag * (Grounded ? 1f : .23f);
            // Turning changes the tyre frame first. Lateral grip then pulls velocity
            // into the new heading over time, preserving momentum through a slide.
            var lateral = Mathf.Clamp(sideways * (slide ? .87f : 6.8f), -32f, 32f) * traction;
            Car.Velocity += (forward * push - right * lateral) * TickDelta;
            Car.Position += new Vector3(Car.Velocity.x, 0f, Car.Velocity.z) * TickDelta;
            Slip = Mathf.Abs(sideways);
            WheelSpin = Mathf.Repeat(WheelSpin + speed * TickDelta / .746f * Mathf.Rad2Deg, 360f);

            Suspend(forward, right, thrust, lateral);
            ResolveSides(Car, Truck, 5.38f, 12.78f, 7f);
            Grounded |= ResolveWorld(Car, false);
            Speed = Vector3.Dot(forward, Car.Velocity);
        }

        void Suspend(Vector3 forward, Vector3 right, float thrust, float lateral)
        {
            Car.Rotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, Car.Yaw, -roll * Mathf.Rad2Deg);
            float lift = 0f, pitchMoment = 0f, rollMoment = 0f, bottom = 0f, closing = 0f;
            for (var i = 0; i < 4; i++)
            {
                var x = i < 2 ? -HalfTrack : HalfTrack;
                var z = (i & 1) == 0 ? HalfBase : -HalfBase;
                var station = Car.Position + Car.Rotation * new Vector3(x, 0f, z);
                var floor = world.Height(station.x, station.z);
                var rise = freshRoad ? 0f : Mathf.Clamp((floor - road[i]) / TickDelta, -35f, 35f);
                road[i] = floor;
                var compression = floor - station.y;
                WheelTravel[i] = Mathf.Clamp(compression, -.37f, .22f);
                bottom = Mathf.Max(bottom, compression - .28f);
                if (compression < -.31f) continue;

                // Damping sees the velocity of the individual hub, including
                // changes in road height. Springs only push and may unload.
                var relative = Car.Velocity.y + z * pitchRate - x * rollRate - rise;
                var force = Mathf.Clamp(Gravity + compression * 139f - relative * 13f, 0f, 222f) * .25f;
                if (force <= 0f) continue;
                lift += force;
                pitchMoment += force * z;
                rollMoment -= force * x;
                closing = Mathf.Max(closing, -relative);
            }
            freshRoad = false;
            Grounded = lift > 0f;
            if (Grounded && AirTime > .14f)
            {
                LastJump = AirTime;
                if (closing > 11f) RecordImpact(closing * .63f, Vector3.up);
            }
            AirTime = Grounded ? 0f : AirTime + TickDelta;
            pitchRate += (pitchMoment / 2.92f + thrust * .145f - (Grounded ? 0f : pitch * 2.8f + 1.1f)) * TickDelta;
            rollRate += (rollMoment / 1.58f - lateral * .13f - (Grounded ? 0f : roll * 3f)) * TickDelta;
            pitchRate = Mathf.Clamp(pitchRate, -1.65f, 1.65f) * (Grounded ? .986f : .981f);
            rollRate = Mathf.Clamp(rollRate, -1.8f, 1.8f) * (Grounded ? .981f : .974f);
            pitch = Mathf.Clamp(pitch + pitchRate * TickDelta, -.78f, .78f);
            roll = Mathf.Clamp(roll + rollRate * TickDelta, -.8f, .8f);
            Car.Rotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, Car.Yaw, -roll * Mathf.Rad2Deg);

            var along = (road[0] + road[2] - road[1] - road[3]) / (4f * HalfBase);
            var across = (road[2] + road[3] - road[0] - road[1]) / (4f * HalfTrack);
            var grade = Vector3.ClampMagnitude(forward * along + right * across, .62f);
            var padLift = Pads * (Boosting ? 2.8f : .54f);
            Car.Velocity += (Vector3.up * (lift - Gravity + padLift) - grade * lift) * TickDelta;
            Car.Position.y += Car.Velocity.y * TickDelta + bottom * .42f;
            var belly = world.Height(Car.Position.x, Car.Position.z) - .23f;
            if (Car.Position.y >= belly) return;
            Car.Position.y = belly;
            Car.Velocity.y = Mathf.Max(0f, Car.Velocity.y);
        }
    }
}

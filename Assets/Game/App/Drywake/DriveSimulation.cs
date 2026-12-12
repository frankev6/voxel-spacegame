using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5. The world owns terrain, solid contacts and the fitted parts.</summary>
    internal interface IDriveWorld
    {
        float Height(float x, float z);
        bool Contact(Vector3 origin, Quaternion rotation, bool onFoot, out Vector3 normal, out float depth);
        float Mass { get; }
        float Power { get; }
        int Wheels { get; }
    }

    internal struct DriveInput
    {
        public float Throttle, Steer, Yaw;
        public bool Boost, Brake, Jump;
        public bool Interact, Recover, Garage;
    }

    internal sealed class DriveBody
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation = Quaternion.identity;
        public float Yaw;
    }

    /// <summary>SPEC-94 §5. One 60 Hz simulation owner. Origins are at ground level, facing local +Z.</summary>
    internal sealed partial class DriveSimulation
    {
        public const float TickDelta = 1f / 60f;
        const float Gravity = 19.1f;
        const float TruckSpeed = 12f;
        const int MaxPads = 3;

        readonly IDriveWorld world;
        readonly float referenceMass;
        int messageTicks;
        float route = 43f;

        public readonly DriveBody Car = new DriveBody();
        public readonly DriveBody Diver = new DriveBody();
        public readonly DriveBody Truck = new DriveBody();
        public bool OnFoot { get; private set; }
        public bool OnDeck { get; private set; }
        public bool Flying { get; private set; }
        public bool Carrying { get; private set; }
        public int Pads { get; private set; }
        public float Fuel { get; private set; } = 1f;
        public float Boost { get; private set; } = 1f;
        public float Impact { get; private set; }
        public Vector3 ImpactNormal { get; private set; }
        public string Message { get; private set; } = string.Empty;

        public DriveSimulation(IDriveWorld world)
        {
            this.world = world;
            referenceMass = Mathf.Max(1f, world.Mass);
            ResetCar(Vector3.zero, 0f);
            PlaceTruck();
        }

        public void Step(DriveInput input)
        {
            Impact = 0f;
            ImpactNormal = Vector3.zero;
            if (messageTicks > 0 && --messageTicks == 0) Message = string.Empty;
            if (input.Garage)
            {
                if (Carrying) Say("Return the pad to the garage first");
                else
                {
                    ResetCar(Vector3.zero, 0f);
                    Board();
                    Say("Keel at the garage");
                }
            }
            else if (input.Recover)
            {
                if (OnFoot)
                {
                    if (Carrying && (Diver.Position - Car.Position).sqrMagnitude > 25f)
                        Say("Bring the pad back to the Keel");
                    else Board();
                }
                else
                {
                    ResetCar(Car.Position - Car.Rotation * Vector3.forward * 4f, Car.Yaw + 180f);
                    Say("Keel recovered");
                }
            }
            else if (input.Interact) Interact();

            MoveTruck();
            Drive(OnFoot ? default : input);
            if (OnFoot) MoveDiver(input);
            else Fuel = Mathf.Min(1f, Fuel + TickDelta * .55f);

            if (Carrying)
            {
                var toGarage = (OnFoot ? Diver : Car).Position - new Vector3(0f, 0f, -14f);
                if (toGarage.sqrMagnitude < 17f * 17f)
                {
                    Carrying = false;
                    Pads++;
                    Say("Lift pad installed  /  Boost carries farther");
                }
            }
        }

        void Say(string text)
        {
            Message = text;
            messageTicks = 144;
        }

        void RecordImpact(float speed, Vector3 normal)
        {
            if (speed <= Impact || speed < 3f) return;
            Impact = speed;
            ImpactNormal = normal;
        }

        void Resolve(DriveBody body, bool onFoot, Vector3 normal, float depth, Vector3 surfaceVelocity)
        {
            body.Position += normal * depth;
            var into = Vector3.Dot(surfaceVelocity - body.Velocity, normal);
            if (into <= 0f) return;
            body.Velocity += normal * into * (onFoot ? 1f : 1.24f);
            if (!onFoot)
            {
                RecordImpact(into, normal);
                yawRate -= Vector3.Dot(normal, Car.Rotation * Vector3.right) * Mathf.Min(85f, into * 2.1f);
            }
        }

        bool ResolveWorld(DriveBody body, bool onFoot)
        {
            var supported = false;
            for (var i = 0; i < 3; i++)
            {
                if (!world.Contact(body.Position, body.Rotation, onFoot, out var normal, out var depth)
                    || depth <= 0f || normal.sqrMagnitude < .001f) break;
                normal.Normalize();
                Resolve(body, onFoot, normal, depth, Vector3.zero);
                supported |= normal.y > .62f;
            }
            return supported;
        }

        void PlaceTruck()
        {
            // The haul road runs alongside the jump, then loops west of the start.
            const float left = -9.5f, south = -32f, north = 350f, radius = 68f;
            const float straight = north - south;
            const float arc = Mathf.PI * radius;
            const float lap = 2f * (straight + arc);
            if (route >= lap) route -= lap;
            float x, z, radians;
            if (route < straight)
            {
                x = left;
                z = south + route;
                radians = 0f;
            }
            else if (route < straight + arc)
            {
                radians = -(route - straight) / radius;
                x = left - radius * (1f - Mathf.Cos(radians));
                z = north - radius * Mathf.Sin(radians);
            }
            else if (route < 2f * straight + arc)
            {
                x = left - 2f * radius;
                z = north - (route - straight - arc);
                radians = -Mathf.PI;
            }
            else
            {
                radians = -(route - 2f * straight) / radius;
                x = left - radius * (1f - Mathf.Cos(radians));
                z = south - radius * Mathf.Sin(radians);
            }
            var dx = 8f * Mathf.Sin(radians);
            var dz = 8f * Mathf.Cos(radians);
            var front = world.Height(x + dx, z + dz);
            var rear = world.Height(x - dx, z - dz);
            Truck.Yaw = radians * Mathf.Rad2Deg;
            Truck.Position = new Vector3(x, (front + rear) * .5f, z);
            Truck.Rotation = Quaternion.Euler(-Mathf.Atan2(front - rear, 16f) * Mathf.Rad2Deg, Truck.Yaw, 0f);
            Truck.Velocity = new Vector3(dx, 0f, dz) * (TruckSpeed / 8f);
        }

        void MoveTruck()
        {
            var local = Quaternion.Inverse(Truck.Rotation) * (Diver.Position - Truck.Position);
            var oldVelocity = Truck.Velocity;
            route += TruckSpeed * TickDelta;
            PlaceTruck();
            if (!OnDeck) return;
            // Transport the contact point with the actual deck rotation through bends.
            Diver.Position = Truck.Position + Truck.Rotation * local;
            Diver.Velocity += Truck.Velocity - oldVelocity;
        }

        static float DeckHeight(float localZ)
        {
            return localZ < -.84f ? 7.28f : localZ > 4.97f ? 7.06f : 4.28f;
        }

        void ResolveSides(DriveBody body, DriveBody obstacle, float width, float length, float height)
        {
            var local = Quaternion.Inverse(obstacle.Rotation) * (body.Position - obstacle.Position);
            var dx = width - Mathf.Abs(local.x);
            var dz = length - Mathf.Abs(local.z);
            if (dx <= 0f || dz <= 0f || local.y >= height || local.y < -3f) return;
            var axis = dx < dz ? Vector3.right * Mathf.Sign(local.x) : Vector3.forward * Mathf.Sign(local.z);
            Resolve(body, body == Diver, obstacle.Rotation * axis, Mathf.Min(dx, dz), obstacle.Velocity);
        }
    }
}

using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class DriveSimulation
    {
        public bool DiverGrounded { get; private set; }

        void Board()
        {
            OnFoot = OnDeck = Flying = DiverGrounded = false;
            Say("Keel  /  Driver seat");
        }

        void Interact()
        {
            if (!OnFoot)
            {
                // Try the side facing the convoy first, then the far door and roof.
                var exit = Car.Position + Car.Rotation * new Vector3(-2.45f, 1.15f, 0f);
                var rotation = Quaternion.Euler(0f, Car.Yaw, 0f);
                if (BlockedExit(exit, rotation))
                    exit = Car.Position + Car.Rotation * new Vector3(2.45f, 1.15f, 0f);
                if (BlockedExit(exit, rotation))
                    exit = Car.Position + Car.Rotation * Vector3.up * 2.65f;
                if (BlockedExit(exit, rotation))
                {
                    Say("Exit blocked");
                    return;
                }
                OnFoot = true;
                Diver.Yaw = Car.Yaw;
                Diver.Rotation = rotation;
                Diver.Position = exit;
                Diver.Velocity = Car.Velocity;
                if (Mathf.Abs(Speed) > 6f) Diver.Velocity.y = Mathf.Max(7f, Diver.Velocity.y);
                Say("Diver  /  Hold jump for jets");
                return;
            }

            if (OnDeck && !Carrying && Pads < MaxPads)
            {
                var point = Quaternion.Inverse(Truck.Rotation) * (Diver.Position - Truck.Position);
                if (point.z < -1.2f && point.y > 6.8f)
                {
                    Carrying = true;
                    Say("Lift pad taken  /  Return to the garage");
                }
                else Say("Jet onto the rear roof for a lift pad");
                return;
            }
            if ((Diver.Position - Car.Position).sqrMagnitude <= 4.7f * 4.7f) Board();
            else Say("Move closer to the Keel");
        }

        bool BlockedExit(Vector3 p, Quaternion facing)
        {
            if (p.y < world.Height(p.x, p.z)) return true;
            var local = Quaternion.Inverse(Truck.Rotation) * (p - Truck.Position);
            if (Mathf.Abs(local.x) < 4.25f && Mathf.Abs(local.z) < 11f && local.y < DeckHeight(local.z))
                return true;
            return world.Contact(p, facing, true, out _, out var depth) && depth > 0f;
        }

        void MoveDiver(DriveInput input)
        {
            Diver.Yaw = input.Yaw;
            Diver.Rotation = Quaternion.Euler(0f, input.Yaw, 0f);
            var direction = Diver.Rotation * Vector3.ClampMagnitude(new Vector3(input.Steer, 0f, input.Throttle), 1f);
            var supportVelocity = OnDeck ? Truck.Velocity : Vector3.zero;
            Flying = input.Jump && Fuel > 0f;
            var speed = Flying ? 20f : input.Boost ? 10f : 6f;
            if (Carrying) speed *= .91f;
            var desired = direction * speed + supportVelocity;
            var response = DiverGrounded ? .23f : Flying ? .042f : .011f;
            Diver.Velocity.x = Mathf.Lerp(Diver.Velocity.x, desired.x, response);
            Diver.Velocity.z = Mathf.Lerp(Diver.Velocity.z, desired.z, response);
            if (Flying && DiverGrounded) Diver.Velocity.y = 6.7f;
            Diver.Velocity.y = Mathf.Clamp(Diver.Velocity.y + TickDelta * (Flying ? 14f : -17f), -34f, 10.3f);
            // MoveTruck has already advanced a standing Diver. Keep absolute
            // velocity so leaving the deck carries its momentum into free flight.
            Diver.Position += (Diver.Velocity - supportVelocity) * TickDelta;
            var local = Quaternion.Inverse(Truck.Rotation) * (Diver.Position - Truck.Position);
            var roof = DeckHeight(local.z);
            var inside = Mathf.Abs(local.x) <= 3.93f && Mathf.Abs(local.z) <= 10.65f;
            var wasOnDeck = OnDeck;
            OnDeck = inside && local.y >= roof - .68f && local.y <= roof + .12f && Diver.Velocity.y <= 0f;
            if (OnDeck)
            {
                local.y = roof;
                Diver.Position = Truck.Position + Truck.Rotation * local;
                Diver.Velocity.y = 0f;
                if (!wasOnDeck)
                {
                    Diver.Velocity = Truck.Velocity;
                    Say("On deck  /  Take a lift pad from the rear roof");
                }
            }
            else if (local.y < roof - .68f) ResolveSides(Diver, Truck, 4.1f, 10.9f, roof);
            ResolveSides(Diver, Car, 1.89f, 2.98f, 2.35f);
            var floor = world.Height(Diver.Position.x, Diver.Position.z);
            var landed = Diver.Position.y <= floor + .025f && Diver.Velocity.y <= 0f;
            if (landed)
            {
                Diver.Position.y = floor;
                Diver.Velocity.y = 0f;
            }
            DiverGrounded = ResolveWorld(Diver, true) || OnDeck || landed;
            Fuel = Mathf.Clamp01(Fuel + TickDelta * (Flying ? -.34f : DiverGrounded ? .58f : 0f));
        }
    }
}

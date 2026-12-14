using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§3.1, 4.1. Volume III part numbers and signed local sockets in metres.</summary>
    internal static class GarageDesigns
    {
        internal const int Keel = 0, Spar = 1, Mantle = 2, Ballast = 3, Kite = 4, Splinter = 5,
            Needle = 6, Vandal = 7, Undertow = 8, Breakwater = 9, Lantern = 10, Count = 11;
        internal const int Wheel = 6, Chair = 7, Jet = 8, Flotation = 15, Blade = 16, JumpJet = 17,
            Sprint = 18, Tempest = 19, Echo = 20, Rift = 21, Locker = 22, BikeSeat = 23, Pad = 24, Bogie = 25, Trim = 26, Screw = 27;

        internal static string Name(int design) => design switch
        {
            Keel => "Keel", Spar => "Spar", Mantle => "Mantle", Ballast => "Ballast", Kite => "Kite",
            Splinter => "Splinter", Needle => "Needle", Vandal => "Vandal", Undertow => "Undertow",
            Breakwater => "Breakwater", Lantern => "Lantern", _ => throw new ArgumentOutOfRangeException(nameof(design))
        };

        internal static string ContentId(int design) => "vehicle_" + Name(design).ToLowerInvariant();

        internal static int3 Size(int type, int turn = 0)
        {
            // The authoring coordinates are (width, depth, height). The reflection
            // of the minimum corner happens at import. Sizes are always positive.
            int3 size = type switch
            {
                0 or 9 => new int3(1),
                1 or 10 => new int3(2, 1, 2),
                2 or 11 => new int3(3, 1, 2),
                3 => new int3(2, 2, 4),
                4 => new int3(1, 3, 2),
                5 or 14 => new int3(4, 1, 4),
                Wheel => new int3(2, 6, 6),
                Chair => new int3(3, 6, 3),
                Jet or BikeSeat => new int3(2, 2, 3),
                12 => new int3(2, 2, 6),
                13 => new int3(1, 4, 1),
                Flotation => new int3(3, 7, 7),
                Blade => new int3(2, 4, 4),
                JumpJet => new int3(3, 4, 3),
                Sprint => new int3(2, 2, 4),
                Tempest => new int3(4),
                Echo => new int3(3),
                Rift => new int3(2, 2, 3),
                Locker => new int3(4, 3, 4),
                Pad => new int3(6, 2, 6),
                Trim => new int3(2,2,6), Screw => new int3(2,2,2),
                Bogie => new int3(6, 16, 16),
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
            return (turn & 1) == 0 ? size : size.zyx;
        }

        internal static int Strength(int type) => type switch
        {
            >= 9 and <= 14 => 26,
            Flotation => 128, Blade => 44, JumpJet => 75, Sprint => 43,
            Tempest => 106, Echo => 47, Rift => 49,
            Locker => 91, BikeSeat => 39, Pad => 71, Bogie => 250, Trim => 52, Screw => 42, _ => 68
        };

        internal static float Mass(int type) => type switch
        {
            Wheel => 59f, Chair => 32f, Jet or JumpJet => 37f, Flotation => 55f,
            Blade => 14f, Sprint => 21f, Locker => 28f, BikeSeat => 8f,
            Tempest => 51f, Echo => 23f, Rift => 8f, Pad => 44f, Bogie => 790f, Trim => 18f, Screw => 20f,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        internal static bool IsWheel(int type) => type is Wheel or Flotation or Blade or Bogie;
        internal static bool IsSeat(int type) => type is Chair or BikeSeat;
        internal static bool IsTurret(int type) => type is Tempest or Echo or Rift;
        internal static bool IsJet(int type) => type is Jet or JumpJet or Sprint;
        internal static bool Saddle(Fitting part) => part.Type == BikeSeat;
        // Right-hand control pedestal on paired cabs. This preserves the
        // passenger role after deleting a driver seat and through part reordering.
        internal static bool Driver(Fitting part) => Saddle(part) || part.Type == Chair && part.Center.x >= 0f;

        internal static Quaternion Orientation(Fitting part) => quaternion.RotateY(part.Turn * (math.PI * .5f));
        internal static Vector3 Seat(Fitting part) => part.Center + Orientation(part) *
            (Saddle(part) ? new Vector3(0, .18f, .055f) : new Vector3(0, -.385f, .068f));
        internal static Vector3 Controls(Fitting part) => Seat(part) + Orientation(part) *
            (Saddle(part) ? new Vector3(0, .33f, .603f) : new Vector3(0, .31f, .447f));
        internal static Vector3 ThrustAxis(Fitting part) => part.Type == JumpJet ? Vector3.up :
            Orientation(part) * Vector3.forward;
        internal static Vector3 Nozzle(Fitting part) => part.Center - ThrustAxis(part) *
            (part.Type == Jet ? .375f : .5f);

        internal static void ReadSupports(int design, List<Fitting> parts, List<SupportMount> mounts)
        {
            mounts.Clear();
            foreach (var part in parts)
                if (part.Health > 0 && (IsWheel(part.Type) || part.Type == Pad))
                    mounts.Add(new SupportMount(design, part));
        }
    }

    /// <summary>SPEC-94 §5.1. Springs attach at full extension. The plan records the laden hub pose.</summary>
    internal readonly struct SupportMount
    {
        internal readonly Fitting Part;
        internal readonly Vector3 Hub, Forward, Axis;
        internal readonly float Radius, Width, Droop, Bump, Steering;
        internal readonly bool Powered, Hover;

        internal SupportMount(int design, Fitting part)
        {
            Part = part;
            Hub = part.Center;
            Forward = GarageDesigns.Orientation(part) * Vector3.forward;
            Axis = Vector3.up;
            Hover = part.Type == GarageDesigns.Pad;
            Width = GarageDesigns.Size(part.Type).x * VoxelShape.Cell;
            Radius = Hover ? .75f : part.Size.y * (VoxelShape.Cell * .5f);
            Droop = Hover ? .62f : part.Type == GarageDesigns.Bogie ? .51f :
                design == GarageDesigns.Mantle ? .49f : Radius * .44f;
            Bump = Hover ? .42f : Mathf.Min(.236f, Radius * .356f);
            bool front = Hub.z > .28f;
            bool bike = design is GarageDesigns.Needle or GarageDesigns.Vandal;
            Powered = !front || !bike && design != GarageDesigns.Splinter;
            Steering = front ? 1f : 0f;
            if (design == GarageDesigns.Breakwater)
                Steering = Hub.z > 6f ? 1f : front ? .64f : Hub.z < -6f ? -.19f : 0f;
            else if (design == GarageDesigns.Mantle && Hub.z < -1f)
                Steering = -.24f;
        }
    }
}

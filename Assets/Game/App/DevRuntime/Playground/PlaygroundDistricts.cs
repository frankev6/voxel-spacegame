#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using Game.Data.Definitions;
using Game.Galaxy.Components;
using Game.Presentation.Presenters;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.App.DevRuntime.Playground
{
    /// <summary>DEV-034: the district map's teleport in the playground (ADR-0125). A district with a playground place runs that place's
    /// goto; an empty one is a spot at its world position (km from the playground's origin) with a plain stand-in for its host, and the
    /// ship arrives a little south of it, facing north toward it. Bound to the district map while the playground runs.</summary>
    internal sealed class PlaygroundDistricts : IDistrictTravel, IDisposable
    {
        const double PlaceRadius = 4000, EmptyRadius = 30000;   // how close counts as "at" a district (m)
        readonly DevRuntimeHost host;
        readonly DevPlayground playground;
        readonly DistrictStandIns standIns = new();
        DistrictMapPresenter presenter;
        DistrictDefinition current;
        internal PlaygroundDistricts(DevRuntimeHost host, DevPlayground playground) { this.host = host; this.playground = playground; }

        public DistrictDefinition Current => current;
        /// <summary>The empty district the player is at (for the zone name), or null.</summary>
        internal DistrictDefinition CurrentEmpty => current != null && current.IsEmpty ? current : null;

        internal void Attach()
        {
            if (!host.Context.TryGetService<DistrictMapPresenter>(out var found)) return;
            presenter = found; presenter.BindTravel(this);
        }
        internal void Detach()
        {
            presenter?.UnbindTravel(this); presenter = null; current = null;
            standIns.Clear();
        }

        internal void Tick(bool located, double3 ship)
        {
            var before = current; current = null;
            if (presenter == null) return;
            if (located)
            {
                double best = double.MaxValue;
                foreach (var d in presenter.Districts)
                {
                    double distance = math.distance(ship.xz, Universe(d).xz);
                    if (distance < (d.IsEmpty ? EmptyRadius : PlaceRadius) && distance < best) { best = distance; current = d; }
                }
            }
            if (!ReferenceEquals(before, current)) presenter.Refresh();
            if (host.Context.TryGetFrame(out var frame)) standIns.Tick(presenter.Districts, playground.Origin, frame, located ? ship : default, located);
        }

        /// <summary>The district's centre in universe metres (on the flight plane).</summary>
        internal double3 Universe(DistrictDefinition d) => playground.Origin + new double3(d.WorldKm.x * 1000.0, 0, d.WorldKm.y * 1000.0);

        public bool CanTeleport(DistrictDefinition district, out string reason)
        {
            reason = "";
            if (district == null) { reason = "No district selected."; return false; }
            if (!playground.Active) { reason = DistrictMapPresenter.NoTravel; return false; }
            if (host.Context.PlayerShipRoot == Unity.Entities.Entity.Null) { reason = "No ship to teleport."; return false; }
            if (Game.Core.Services.TryGet<Game.Core.Net.ICoopSession>(out var coop) && coop.Role != Game.Core.Net.SimRoleKind.Solo)
            { reason = "Teleport is solo only."; return false; }
            if (ReferenceEquals(district, current)) { reason = "You are already here."; return false; }
            return true;
        }

        public bool Teleport(DistrictDefinition district, out string message)
        {
            if (!CanTeleport(district, out message)) return false;
            if (!district.IsEmpty)
            {
                var result = host.Commands.Execute(district.PlaygroundGoto, host.Context);
                bool ok = result.Kind != DevResultKind.Failed;
                message = ok ? "Teleported to " + district.DisplayName + "." : "Teleport failed: " + result.Text;
                return ok;
            }
            if (!host.Context.TryGetFrame(out var frame)) { message = "Teleport failed: no frame origin."; return false; }
            var arrival = Universe(district) + new double3(Arrival(district.Host).x, 0, Arrival(district.Host).y);
            DevEcs.TeleportRoot(host.Context.EntityManager, host.Context.PlayerShipRoot, (float3)(arrival - frame.OriginInStarSystem), quaternion.identity);
            current = district; presenter?.Refresh();
            message = "Teleported to " + district.DisplayName + " (" + DistrictText.Kind(district.Kind) + "). Nothing is built here yet.";
            return true;
        }

        /// <summary>Where the ship arrives, from the district's centre (m, x east, y north): south of the stand-in, facing it.</summary>
        internal static float2 Arrival(DistrictHost host) => host switch
        {
            DistrictHost.Planet => new float2(0, -4000),
            DistrictHost.GiantAsteroidInterior => new float2(0, -5200),
            _ => new float2(0, -2600),
        };

        public void Dispose() => Detach();
    }

    /// <summary>DEV-034: plain stand-ins for the empty districts' hosts: grey rock, dark hull, a platform over a planet, and so on. No
    /// colliders (the ship flies through them) and no simulation: GameObjects placed from double positions just before each frame
    /// renders, like the Hollow system's bodies (they would shake while cruising if placed a frame early). Each one is built when the
    /// ship comes within <see cref="BuildRadius"/> and stays until the playground is left.</summary>
    internal sealed class DistrictStandIns
    {
        const double BuildRadius = 400000, ShowRadius = 600000;
        readonly Dictionary<DistrictDefinition, GameObject> built = new();
        readonly List<UnityEngine.Object> owned = new();
        IReadOnlyList<DistrictDefinition> districts;
        double3 origin; FrameOrigin frame; bool ready, hooked;
        Material rock, hull, metal, dark, beacon;

        internal void Tick(IReadOnlyList<DistrictDefinition> list, double3 playgroundOrigin, FrameOrigin frameNow, double3 ship, bool located)
        {
            districts = list; origin = playgroundOrigin; frame = frameNow; ready = true;
            if (!hooked) { RenderPipelineManager.beginContextRendering += OnRender; hooked = true; }
            if (!located) return;
            foreach (var d in list)
            {
                if (!d.IsEmpty || built.ContainsKey(d)) continue;
                if (math.distance(ship.xz, Centre(d).xz) < BuildRadius) built[d] = Build(d);
            }
        }
        double3 Centre(DistrictDefinition d) => origin + new double3(d.WorldKm.x * 1000.0, 0, d.WorldKm.y * 1000.0);

        void OnRender(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (!ready || districts == null) return;
            var camera = Camera.main; if (camera == null) return;
            double3 eye = (double3)(float3)camera.transform.position + frame.OriginInStarSystem;
            foreach (var pair in built)
            {
                if (pair.Value == null) continue;
                double3 centre = Centre(pair.Key);
                bool show = math.distance(eye.xz, centre.xz) < ShowRadius;
                if (pair.Value.activeSelf != show) pair.Value.SetActive(show);
                if (show) pair.Value.transform.position = (Vector3)(float3)(centre - frame.OriginInStarSystem);
            }
        }

        internal void Clear()
        {
            if (hooked) { RenderPipelineManager.beginContextRendering -= OnRender; hooked = false; }
            foreach (var go in built.Values) if (go != null) UnityEngine.Object.Destroy(go);
            built.Clear();
            foreach (var o in owned) if (o != null) UnityEngine.Object.Destroy(o);
            owned.Clear(); rock = hull = metal = dark = beacon = null; ready = false; districts = null;
        }

        GameObject Build(DistrictDefinition d)
        {
            Materials();
            var root = new GameObject("District stand-in: " + d.DisplayName);
            switch (d.Host)
            {
                case DistrictHost.LargeAsteroidSurface:
                    Part(root, PrimitiveType.Sphere, rock, new Vector3(0, -760, 0), new Vector3(1700, 1150, 1450), Quaternion.Euler(8, 20, 5));
                    Base(root, new Vector3(0, -200, 0));
                    break;
                case DistrictHost.GiantAsteroidInterior:
                    Part(root, PrimitiveType.Sphere, rock, Vector3.zero, new Vector3(5200, 3900, 4700), Quaternion.Euler(4, 35, 0));
                    // the way in: a dark mouth on the face toward the arrival point
                    Part(root, PrimitiveType.Cylinder, dark, new Vector3(0, 0, -2300), new Vector3(700, 6, 520), Quaternion.Euler(90, 0, 0));
                    Beacon(root, new Vector3(0, 380, -2330));
                    break;
                case DistrictHost.LargeSpaceship:
                    Part(root, PrimitiveType.Cube, hull, Vector3.zero, new Vector3(3200, 460, 560), Quaternion.identity);
                    Part(root, PrimitiveType.Cube, hull, new Vector3(-1100, 360, 0), new Vector3(420, 260, 300), Quaternion.identity);   // bridge
                    Part(root, PrimitiveType.Cube, metal, new Vector3(1700, 0, 0), new Vector3(260, 520, 640), Quaternion.identity);    // engines
                    Beacon(root, new Vector3(-1100, 520, 0));
                    break;
                case DistrictHost.OrbitalPlatform:
                    Planet(root, 40000, 7000, new Color(.22f, .38f, .28f));
                    Part(root, PrimitiveType.Cylinder, metal, new Vector3(0, -80, 0), new Vector3(950, 22, 950), Quaternion.identity);
                    Part(root, PrimitiveType.Cylinder, hull, new Vector3(0, 120, 0), new Vector3(140, 200, 140), Quaternion.identity);
                    Part(root, PrimitiveType.Cylinder, metal, new Vector3(0, -2600, 0), new Vector3(30, 2500, 30), Quaternion.identity);   // the tether down
                    Beacon(root, new Vector3(0, 340, 0));
                    break;
                case DistrictHost.Planet:
                    Planet(root, 60000, 3500, new Color(.50f, .62f, .74f));
                    break;
                case DistrictHost.DeepSpaceStation:
                    Part(root, PrimitiveType.Cylinder, hull, Vector3.zero, new Vector3(160, 480, 160), Quaternion.identity);
                    Part(root, PrimitiveType.Cylinder, metal, Vector3.zero, new Vector3(780, 18, 780), Quaternion.identity);
                    Part(root, PrimitiveType.Cylinder, metal, new Vector3(0, 300, 0), new Vector3(420, 14, 420), Quaternion.identity);
                    Beacon(root, new Vector3(0, 520, 0));
                    break;
                case DistrictHost.MoonSurface:
                    Planet(root, 18000, 450, new Color(.30f, .30f, .28f));
                    Base(root, new Vector3(0, -440, 0));
                    break;
                case DistrictHost.GasGiantCloudRig:
                    Planet(root, 90000, 4500, new Color(.62f, .47f, .30f));
                    Part(root, PrimitiveType.Cylinder, metal, new Vector3(0, -120, 0), new Vector3(560, 30, 560), Quaternion.identity);
                    Part(root, PrimitiveType.Cylinder, metal, new Vector3(0, -2300, 0), new Vector3(24, 2200, 24), Quaternion.identity);   // the sounding line
                    Beacon(root, new Vector3(0, 60, 0));
                    break;
                case DistrictHost.Wreck:
                    Part(root, PrimitiveType.Cube, hull, new Vector3(-700, 0, 0), new Vector3(1500, 420, 520), Quaternion.Euler(0, 6, 9));
                    Part(root, PrimitiveType.Cube, hull, new Vector3(900, -80, 60), new Vector3(1150, 400, 500), Quaternion.Euler(4, -14, -16));
                    Part(root, PrimitiveType.Cube, metal, new Vector3(120, -40, 20), new Vector3(180, 300, 380), Quaternion.Euler(20, 30, 40));   // debris in the break
                    Beacon(root, new Vector3(100, 260, 0));
                    break;
            }
            root.SetActive(false);   // placed and shown on the next render
            return root;
        }

        void Base(GameObject root, Vector3 at)
        {
            Part(root, PrimitiveType.Cube, metal, at + new Vector3(0, 40, 0), new Vector3(220, 80, 160), Quaternion.identity);
            Part(root, PrimitiveType.Cylinder, metal, at + new Vector3(160, 60, 0), new Vector3(90, 60, 90), Quaternion.identity);
            Beacon(root, at + new Vector3(0, 160, 0));
        }
        void Planet(GameObject root, float radius, float depth, Color color)
        {
            var m = Own(new Material(Lit()) { name = "district planet" }); m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", .1f);
            Part(root, PrimitiveType.Sphere, m, new Vector3(0, -(radius + depth), 0), Vector3.one * radius * 2, Quaternion.identity);
        }
        void Beacon(GameObject root, Vector3 at) => Part(root, PrimitiveType.Sphere, beacon, at, Vector3.one * 36, Quaternion.identity);

        void Part(GameObject root, PrimitiveType type, Material material, Vector3 at, Vector3 size, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(type);
            var collider = go.GetComponent<Collider>(); if (collider != null) UnityEngine.Object.Destroy(collider);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = at; go.transform.localRotation = rotation; go.transform.localScale = size;
            var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }

        void Materials()
        {
            if (rock != null) return;
            rock = Make(new Color(.24f, .21f, .19f), .15f); hull = Make(new Color(.17f, .18f, .17f), .3f); metal = Make(new Color(.36f, .37f, .35f), .45f);
            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Lit();
            dark = Own(new Material(unlit) { name = "district mouth" }); dark.SetColor("_BaseColor", new Color(.01f, .01f, .012f));
            beacon = Own(new Material(unlit) { name = "district beacon" }); beacon.SetColor("_BaseColor", new Color(4f, 3.5f, 2.8f));
        }
        Material Make(Color color, float smoothness)
        {
            var m = Own(new Material(Lit()) { name = "district stand-in" });
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smoothness); return m;
        }
        static Shader Lit() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        T Own<T>(T o) where T : UnityEngine.Object { owned.Add(o); return o; }
    }
}
#endif

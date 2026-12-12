using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. Converts the same occupied volumes into road contacts, camera stops and edits.</summary>
    internal sealed class Valley : IDriveWorld, IDisposable
    {
        readonly VoxelShape suit = new VoxelShape();
        internal readonly Badlands Rocks;
        internal readonly Sand Dunes;
        internal readonly MotorPool Car, Garage;
        internal readonly DriveSimulation Sim;
        internal int RecentCut;
        internal string Notice = "";
        int cooldown, lifetime;
        public float Mass => Car.Shape.Mass;
        public int Wheels => Car.Wheels;
        public float Power => Car.Jets*.5f;

        internal Valley(ModelLibrary art, Transform root, Material surface)
        {
            Dunes = new Sand(root,surface);
            Rocks = new Badlands(root,surface);
            Rocks.Populate();
            suit.Refit(new List<Fitting> { new Fitting(1,new int3(-1,0,-1),new int3(2,7,2)) });
            Car = new MotorPool(art,false);
            Garage = new MotorPool(art,true);
            Sim = new DriveSimulation(this);
        }

        public float Height(float x, float z) => Dunes.Height(x,z);

        public bool Contact(Vector3 origin, Quaternion rotation, bool onFoot, out Vector3 normal, out float depth)
        {
            normal = default;
            depth = 0;
            int radius = onFoot ? 2 : Car.Radius;
            var body = onFoot ? suit.Blob : Car.Shape.Blob;
            bool hit = Rocks.Contact(origin,rotation,body,radius,ref normal,ref depth);
            var offset = origin-Garage.Root.position;
            if (offset.sqrMagnitude < (Garage.Radius+radius)*(Garage.Radius+radius))
                hit |= VoxelShape.Touch(Garage.Shape.Blob,offset,rotation,body,ref normal,ref depth);
            // Keep the body inside the finite road mesh, beyond the last dune.
            var margin = new Vector3(Mathf.Clamp(origin.x,-366,302),origin.y,Mathf.Clamp(origin.z,-238,686)) - origin;
            if (margin.sqrMagnitude > depth*depth)
            {
                depth = margin.magnitude;
                normal = margin/depth;
                return true;
            }
            return hit;
        }

        internal void Step(DriveInput input)
        {
            if (cooldown > 0) cooldown--;
            if (lifetime > 0 && --lifetime == 0) Notice = "";
            if (input.Garage && !Sim.Carrying) Car.Restore();
            Sim.Step(input);
            if (Sim.Impact > 11 && Car.Strike(Sim.ImpactNormal,Sim.Impact))
                Tell("PLATE LOST    /    G   Repair at the garage");
        }

        void Tell(string text)
        {
            Notice = text;
            lifetime = 90;
        }

        internal bool Trace(Vector3 from, Vector3 direction, float range, out Vector3 point)
        {
            for (float t = .1f; t <= range; t += .1f)
            {
                point = from + t*direction;
                if (Rocks.Solid(point) || point.y < Height(point.x,point.z)) return true;
            }
            point = from + direction*range;
            return false;
        }

        internal void Drill(Ray aim)
        {
            if (cooldown > 0) return;
            cooldown = 14;
            if (!Trace(aim.origin,aim.direction,38,out var p))
            {
                Tell("OUT OF REACH    /    Aim at rock or sand");
                return;
            }
            RecentCut = Rocks.Cut(p,2.35f);
            if (RecentCut == 0) Dunes.Cut(p);
            Tell(RecentCut > 0 ? RecentCut + "   ROCK CELLS CUT" : "SAND SCOOPED");
        }

        internal bool Pick(Ray ray, out MotorPool build, out int3 target, out int3 free)
        {
            // Traverse neighbouring face cells. Reject edge-only placements, including diagonal ray steps.
            float best = 7;
            build = null;
            target = free = default;
            for (int i = 0; i < 2; i++)
            {
                var grid = i == 0 ? Car : Garage;
                if ((ray.origin-grid.Root.position).magnitude > grid.Radius+best) continue;
                var local = grid.Root.InverseTransformPoint(ray.origin);
                var dir = grid.Root.InverseTransformDirection(ray.direction);
                int3 prev = (int3)math.floor((float3)local/VoxelShape.Cell);
                for (float t = .04f; t < best; t += .04f)
                {
                    var cell = (int3)math.floor((float3)(local+t*dir)/VoxelShape.Cell);
                    if (math.all(cell == prev)) continue;
                    if (grid.At(cell) != null)
                    {
                        if (math.csum(math.abs(cell-prev)) == 1)
                        {
                            best = t;
                            build = grid;
                            target = cell;
                            free = prev;
                        }
                        break;
                    }
                    prev = cell;
                }
            }
            return build != null && !Trace(ray.origin,ray.direction,best,out _);
        }

        internal void Edit(Ray ray, int type)
        {
            if (!Pick(ray,out var grid,out var cell,out var free)) { Tell("AIM AT A NEARBY FACE"); return; }
            bool ok = grid.Edit(type < 0 ? cell : free,type);
            Tell(ok ? grid.Root.name + "   /   " + Mathf.RoundToInt(grid.Shape.Mass) + " KG" : "KEEP RUNNING GEAR CLEAR");
        }

        public void Dispose()
        {
            Car.Dispose();
            Garage.Dispose();
            suit.Dispose();
            Rocks.Dispose();
            Dunes.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Collider = Unity.Physics.Collider;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§4.1,5.3,6. Terrain and works have distinct resolutions. All probes,
    /// structural edits and render rebuilds consume the same committed occupancy.</summary>
    internal sealed partial class Badlands : IGroundWorld, IDisposable
    {
        const float Cell = .5f;
        readonly VoxelBank stone, works;
        readonly VoxelBank stalls = new VoxelBank(null,null,4);
        internal readonly LastCrossing Crossing;
        readonly Sand ownedDunes;
        readonly CableWorks rigging;
        readonly GroundLitter litter;
        internal void Animate(Vector3 point,float seconds)
        {
            rigging?.Update(this,seconds);
            litter?.Update(this,point);
        }
        Sand dunes;
        readonly List<int3> seeds = new List<int3>();
        readonly List<int3> footings = new List<int3>();
        internal Action<Vector3,Vector3> Detached;
        internal Vector3 LastCut { get; private set; }
        internal int LastRemoval { get; private set; }
        internal uint Revision { get; private set; }

        internal Badlands(Transform parent = null,Material surface = null,Sand sand = null)
        {
            if (sand == null) ownedDunes = new Sand(parent,surface);
            dunes = sand;
            stone = (sand ?? ownedDunes).Bank;
            works = new VoxelBank(parent,surface,4);
            Crossing = new LastCrossing(parent,surface);
            if (surface != null)
            {
                rigging = new CableWorks(parent,surface);
                litter = new GroundLitter(parent,surface);
            }
        }

        internal static float Noise(int x,int y) => ((math.hash(new int2(x,y))&1023u)/1023f)-.5f;
        internal void Column(int x,int z,int bottom,int top) => stone.Column(x,z,bottom,top);
        internal bool Solid(Vector3 p) => Crossing.Solid(p) || stone.Solid(p) || works.Solid(p) ||
            (p.z < -218 && p.z > -386 && stalls.Solid(p)) ||
            (dunes != null && !dunes.Converted(p.x,p.z) && p.y < dunes.Cap(p.x,p.z,out _));

        // Seed surface probes from the cached sand triangles. Sample still
        // resolves actual support after a cut, including materialised stone.
        internal float UncutHeight(float x,float z) => (dunes ?? ownedDunes).Cap(x,z,out _);

        internal float CellSize(Vector3 p)
        {
            if (Crossing.Solid(p) || works.Solid(p)) return works.Cell;
            if (stone.Solid(p)) return stone.Cell;
            if (Abs(p.x)<72 && Abs(p.z)<56 && p.y >= -.5f) return works.Cell;
            int3 candidate = works.CellOf(p);
            foreach (var d in VoxelBank.Faces)
                if (works.Solid(candidate+d)) return works.Cell;
            return stone.Cell;
        }

        public bool Sample(Vector3 origin,float range,out GroundHit hit)
        {
            hit = default;
            if (range < 0) return false;
            float h = float.NegativeInfinity;
            Vector3 n = Vector3.up;
            GroundSurface kind = GroundSurface.Rock;
            ulong id = 0;
            if (dunes != null && !dunes.Converted(origin.x,origin.z))
            {
                float cap = dunes.Cap(origin.x,origin.z,out Vector3 normal);
                if (cap <= origin.y+.00001f && cap >= origin.y-range-.00001f)
                {
                    h = cap;
                    n = normal;
                    kind = Sand.Surface(origin.x,origin.z);
                    id = 1;
                }
            }
            if (stone.Top(origin,range,out float stoneY,out byte tint) && stoneY > h)
            {
                h = stoneY;
                n = Vector3.up;
                kind = tint == Sand.Crust ? Sand.Surface(origin.x,origin.z) : GroundSurface.Rock;
                id = tint == Sand.Crust ? 1UL : 2UL;
            }
            if (works.Top(origin,range,out float metalY) && metalY >= h)
            {
                h = metalY;
                n = Vector3.up;
                kind = GroundSurface.Metal;
                id = 3;
            }
            if (origin.z < -218 && origin.z > -386 && stalls.Top(origin,range,out float stallY) && stallY>=h)
            {
                h=stallY;
                n=Vector3.up;
                kind=GroundSurface.Metal;
                id=3; // Fixed metal, like the other works. ID 4 belongs to the moving street.
            }
            if (Crossing.Top(origin,range,out float deckY) && deckY>=h)
            {
                hit = new GroundHit {
                    Point = new Vector3(origin.x,deckY,origin.z), Normal = Vector3.up,
                    Clearance = Max(0,origin.y-deckY), Surface = GroundSurface.Metal,
                    Velocity = Crossing.Velocity, Support = LastCrossing.Support,
                    Revision = Revision, Vehicle = true
                };
                return true;
            }
            if (id == 0) return false;
            hit = new GroundHit {
                Point = new Vector3(origin.x,h,origin.z), Normal = n,
                Clearance = Max(0,origin.y-h), Surface = kind, Velocity = Vector3.zero,
                Support = 0x574C440000000000UL | id, Revision = Revision
            };
            return true;
        }

        internal bool Contact(Vector3 p,Quaternion rot,BlobAssetReference<Collider> body,float radius,
            ref Vector3 normal,ref float depth) =>
            stone.Contact(p,rot,body,radius,ref normal,ref depth) |
            works.Contact(p,rot,body,radius,ref normal,ref depth) |
            Crossing.Contact(p,rot,body,radius,ref normal,ref depth) |
            (p.z-radius < -218 && p.z+radius > -386 && stalls.Contact(p,rot,body,radius,ref normal,ref depth));

        bool Anchored(int3 p)
        {
            Vector3 centre = stone.Centre(p);
            if (dunes == null) return p.y <= 0;
            if (!dunes.Converted(centre.x,centre.z))
                return p.y*Cell <= dunes.Cap(centre.x,centre.z,out _)+.001f;
            if (p.y*Cell > Sand.Bed(centre.x,centre.z)+1) return false;
            while (--p.y >= Sounding.Bedrock(centre.z)*2) if (!stone.Solid(p)) return false;
            return true;
        }

        bool Footed(int3 p)
        {
            var below = works.Centre(p)-Vector3.up*works.Cell;
            return stone.Solid(below) || (dunes != null && !dunes.Converted(below.x,below.z) &&
                p.y*works.Cell <= dunes.Cap(below.x,below.z,out _)+.001f);
        }

        // A metal cell loses a footing if the centre one step below it was in
        // the removed stone. Check both layers, including posts sunk into rock.
        // A whole span can fall far from the incision. Only recheck support
        // after every part of the span has left the grid.
        void LostFooting(int3 stoneCell)
        {
            for (int x=0;x<2;x++)
            for (int z=0;z<2;z++)
            for (int y=1;y<=2;y++)
            {
                var above=2*stoneCell+new int3(x,y,z);
                if (works.Solid(above)) footings.Add(above);
            }
        }

        int Resolve(Vector3 point,int removed)
        {
            int pieces = 12;
            int count = stone.Collapse(seeds,Anchored,Detached,ref pieces,LostFooting);
            count += works.Collapse(footings,Footed,Detached,ref pieces);
            LastCut = point;
            LastRemoval = removed+count;
            stone.Flush();
            works.Flush();
            Revision++;
            return count;
        }

        internal int Cut(Vector3 point,float radius)
        {
            if (radius <= 0) return 0;
            seeds.Clear();
            footings.Clear();
            dunes?.Expose(point,radius);
            int count = stone.Excavate(point,radius,seeds,LostFooting);
            count += works.Excavate(point,radius,footings);
            count += Crossing.Cut(point,radius,Detached);
            if (count > 0) count += Resolve(point,count);
            else stone.Flush();
            return count;
        }

        internal bool Edit(Vector3 centre,int type,bool moving=false)
        {
            if (moving || Crossing.Solid(centre))
            {
                if (type>=0 && Solid(centre)) return false;
                int count=Crossing.Edit(centre,type,Detached);
                if (count<0) return false;
                LastRemoval=count;
                LastCut=centre;
                Revision++;
                return true;
            }
            seeds.Clear();
            footings.Clear();
            var grid = CellSize(centre) < Cell ? works : stone;
            var cell = grid.CellOf(centre);
            if (type < 0)
            {
                if (!Solid(centre) || centre.y <= Sounding.Bedrock(centre.z)+.5f) return false;
                if (!grid.Solid(cell))
                {
                    dunes?.Expose(centre,0);
                    grid = stone;
                    cell = stone.CellOf(centre);
                    if (!grid.Solid(cell)) return false;
                }
                grid.Remove(cell);
                if (grid==stone) LostFooting(cell);
                var adjacent = grid == stone ? seeds : footings;
                foreach (var d in VoxelBank.Faces) adjacent.Add(cell+d);
            }
            else
            {
                if (Solid(centre)) return false;
                bool attached = false;
                foreach (var d in VoxelBank.Faces)
                    attached |= Solid(grid.Centre(cell+d));
                if (!attached) return false;
                grid.Column(cell.x,cell.z,cell.y,cell.y+1,type < 9 ? (byte)1 : (byte)2);
            }
            Resolve(centre,type < 0 ? 1 : 0);
            return true;
        }

#if UNITY_EDITOR
        // Ordered construction is resolved before publication. A full stamp can
        // contain thousands of cells. Share Edit's collapse and mesh flush once.
        internal int StampTrial(Dictionary<int3,byte> rock,Dictionary<int3,byte> metal)
        {
            seeds.Clear();
            footings.Clear();
            void Stamp(VoxelBank bank,Dictionary<int3,byte> cells,List<int3> check)
            {
                foreach(var pair in cells)
                {
                    int3 p=pair.Key;
                    var centre=bank.Centre(p);
                    if(!bank.Solid(p) && Solid(centre))
                        throw new InvalidOperationException("Occupied site cell "+centre);
                    bank.Column(p.x,p.z,p.y,p.y+1,pair.Value);
                    check.Add(p);
                }
            }
            Stamp(stone,rock,seeds);
            Stamp(works,metal,footings);
            return Resolve(default,0);
        }

        internal byte? TrialTint(bool rock,Vector3 p) => (rock?stone:works).TintAt(p);
#endif

        internal Vector3 Wind(Vector3 p,float seconds)
        {
            float gust = .5f+.5f*Sin(.024f*p.x+.009f*p.z-seconds*1.1f+1.7f*Sin(.013f*p.z-seconds*.39f));
            float speed = 3+8*gust*gust;
            if (stone.Top(p+Vector3.up*70,70,out _) || works.Top(p+Vector3.up*30,30,out _)) speed *= .09f;
            else if (Solid(p-Vector3.right*4) || Solid(p-Vector3.right*10)) speed *= .31f;
            return new Vector3(.94f,.035f*gust,.33f+.066f*Sin(seconds+.05f*p.z))*speed;
        }

        public void Dispose()
        {
            Crossing.Dispose();
            litter?.Dispose();
            rigging?.Dispose();
            ownedDunes?.Dispose();
            stalls.Dispose();
            works.Dispose();
        }
    }
}

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class MotorPool
    {
        internal static bool Touching(Fitting a,Fitting b,out bool overlap)
        {
            int3 span = math.min(a.Min+a.Size,b.Min+b.Size)-math.max(a.Min,b.Min);
            overlap=math.all(span>0);
            return math.all(span>=0) && math.csum(math.select(new int3(0),new int3(1),span==0))==1;
        }

        internal Fitting MissingSocket(int type,Vector3 hit)
        {
            Fitting result=null;
            float best=2.8f;
            // A broken custom fitting can snap back into its own socket. A
            // deliberately pulled factory device is still available to refit.
            Search(repairPlan);
            Search(original);
            return result?.Fresh();

            void Search(List<Fitting> plan)
            {
                foreach (var p in plan)
                {
                    if (p.Type!=type || At(p.Min)!=null) continue;
                    float distance=Vector3.Distance(hit,p.Center);
                    if (distance>=best) continue;
                    result=p;
                    best=distance;
                }
            }
        }

        // Reserve the seated Diver's torso and helmet, including the forward
        // lean on a saddle. Open Trestle can span a sight line outside the suit.
        bool BlocksSeat(Fitting seat,Fitting part)
        {
            var bounds=new Bounds(part.Center,(float3)part.Size*VoxelShape.Cell);
            var socket=GarageDesigns.Seat(seat);
            var facing=GarageDesigns.Orientation(seat);
            var head=socket+facing*(GarageDesigns.Saddle(seat)
                ? new Vector3(0,.695f,.38f) : new Vector3(0,.765f,.035f));
            var suit=new Bounds(head,Vector3.one*.36f);
            suit.Encapsulate(new Bounds(socket+Vector3.up*.18f,Vector3.one*.36f));
            if (suit.Intersects(bounds)) return true;
            if (part.Structural && part.Type>=9) return false;

            // Keep the opening to the boarding socket clear from the aisle.
            // The hauler boards from its aft deck, paired cabs from either side.
            var axis=Design==GarageDesigns.Breakwater ? Vector3.back :
                seat.Center.x<0 ? Vector3.left : Vector3.right;
            var opening=new Bounds(socket+Vector3.up*.41f,Vector3.one*.30f);
            opening.Encapsulate(opening.center+facing*axis*3.1f);
            return opening.Intersects(bounds);
        }

        bool FactoryFit(Fitting part)
        {
            foreach (var q in original)
                if (q.Type==part.Type && math.all(q.Min==part.Min) &&
                    math.all(q.Size==part.Size) && q.Turn==part.Turn) return true;
            return false;
        }

        string Clearance(Fitting part,Fitting p,bool factory)
        {
            // Check both orders. An old saddle can conflict with a new guard.
            if ((GarageDesigns.IsSeat(p.Type) && BlocksSeat(p,part) ||
                GarageDesigns.IsSeat(part.Type) && BlocksSeat(part,p)) &&
                !(factory && FactoryFit(p))) return "Seat blocked";
            if (!GarageDesigns.IsWheel(p.Type) && !GarageDesigns.IsWheel(part.Type)) return "";
            var wheel=GarageDesigns.IsWheel(p.Type)?p:part;
            var other=wheel==p?part:p;
            var above=wheel.Min+new int3(0,wheel.Size.y,0);
            if (!part.Structural && factory && FactoryFit(p)) return "";
            if (math.all(other.Min<above+new int3(wheel.Size.x,1,wheel.Size.z)) &&
                math.all(other.Min+other.Size>above)) return "Wheel travel";
            return "";
        }

        internal string Check(Fitting part)
        {
            if (math.any(math.abs(part.Min)>64)) return "Build limit";
            bool factory=FactoryFit(part);
            bool attached=false;
            foreach (var p in Parts)
            {
                attached|=Touching(p,part,out bool overlap);
                if (overlap) return "Occupied";
                string issue=Clearance(part,p,factory);
                if (issue!="") return issue;
            }
            if (!attached) return "Needs support";
            // Damage cannot be used to grow an unbounded repair plan. A new
            // part that replaces a broken one still fits at the limit.
            bool replacing=false;
            if (repairPlan.Count>Parts.Count)
            {
                foreach (var p in repairPlan)
                {
                    Touching(part,p,out bool overlap);
                    if (overlap) { replacing=true; continue; }
                    // A rail beside a missing wheel or seat must not silently
                    // erase that device from the next repair.
                    string issue=Clearance(part,p,factory);
                    if (issue!="") return issue;
                }
            }
            return !replacing && repairPlan.Count>=original.Count+160 ? "Build limit" : "";
        }

        // Only a committed workshop operation rewrites the session plan.
        // Impact loss below changes the live grid alone.
        internal bool Change(uint revision,Fitting remove,Fitting add,Valley world)
        {
            if (Revision!=revision) return false;
            bool prune;
            if (add!=null)
            {
                if (Check(add)!="") return false;
                // The player may have built into a damaged socket. The new
                // choice takes precedence over the missing part at repair.
                prune=repairPlan.Count>Parts.Count && repairPlan.RemoveAll(p=>
                {
                    Touching(add,p,out bool overlap);
                    return overlap;
                })>0;
                repairPlan.Add(add.Fresh());
                Add(add);
            }
            else
            {
                if (Parts.Count<2 || !Parts.Contains(remove)) return false;
                repairPlan.RemoveAll(p=>math.all(p.Min==remove.Min));
                Remove(remove);
                Split(world);
                prune=true;
            }
            if (prune && repairPlan.Count>Parts.Count) PruneUnsupported();
            Refit();
            return true;
        }

        // An edit can remove a whole branch. Trace from the surviving ride
        // through the intended build, including any intact sockets lost in a
        // previous crash. Keep their order stable for deterministic repairs.
        void PruneUnsupported()
        {
            var reachable=new HashSet<Fitting>();
            var queue=new List<Fitting>();
            foreach (var p in repairPlan)
                if (At(p.Min)!=null) { reachable.Add(p); queue.Add(p); }
            for (int i=0;i<queue.Count && reachable.Count<repairPlan.Count;i++)
                foreach (var p in repairPlan)
                    if (!reachable.Contains(p) && Touching(queue[i],p,out _))
                    {
                        reachable.Add(p);
                        queue.Add(p);
                    }
            repairPlan.RemoveAll(p=>!reachable.Contains(p));
        }

        void Split(Valley world)
        {
            // Flood the fitting graph across brick seams. Keep the largest connected mass.
            var groups = new List<List<Fitting>>();
            var visited = new HashSet<Fitting>();
            List<Fitting> keep=null;
            float largest=-1;
            foreach (var seed in Parts)
            {
                if (!visited.Add(seed)) continue;
                var group=new List<Fitting>{seed};
                groups.Add(group);
                float total=0;
                for (int i=0;i<group.Count;i++)
                {
                    var p=group[i];
                    total+=p.CellMass*p.Size.x*p.Size.y*p.Size.z;
                    foreach (var q in Parts)
                        if (!visited.Contains(q) && Touching(p,q,out _))
                        {
                            visited.Add(q);
                            group.Add(q);
                        }
                }
                if (total>largest) { largest=total; keep=group; }
            }
            foreach (var group in groups)
            {
                if (group==keep) continue;
                world?.Detach(this,group,models);
                foreach (var part in group) Remove(part);
            }
        }

        internal bool Strike(Vector3 point,float amount,Valley world)
        {
            if (Parts.Count<2 || amount<1) return false;
            Vector3 local=Body.Local(point);
            Fitting hit=null;
            float closest=float.MaxValue;
            foreach (var part in Parts)
            {
                var offset=math.abs((float3)(local-part.Center))-(float3)part.Size*.125f;
                float d=math.lengthsq(math.max(0,offset));
                if (d>=closest) continue;
                closest=d;
                hit=part;
            }
            hit.Health-=Mathf.RoundToInt(amount);
            if (hit.Health>0) return false;
            world?.Detach(this,new List<Fitting>{hit},models);
            Remove(hit);
            Split(world);
            Refit();
            return true;
        }
    }

    internal sealed partial class DriveSimulation
    {
        // Walking up and working on a rig is enough to select it for recovery,
        // even when the driver seat has been destroyed.
        internal void WorkedOn(MotorPool ride) => Last=ride;
    }

    internal struct Placement
    {
        internal MotorPool Ride;
        internal Fitting Prior, Next;
        internal uint Revision;
        internal Vector3 Point, Free, Size;
        internal Vector3? StreetOrigin;
        internal Quaternion Turn;
        internal string Issue;
        internal bool Found;
    }

    internal sealed partial class Badlands
    {
        // The works bank uses the same quarter-metre cell as the rig. Only
        // structural stock added by Edit and its unpainted equivalent match.
        internal int? StockAt(Vector3 point) =>
            (Crossing.Solid(point) ? Crossing.Tint(point) : works.TintAt(point)) switch
        {
            0 or Switchyard.Steel => 0,
            Switchyard.Iron => 9,
            _ => null
        };
    }

    internal sealed partial class Valley
    {
        internal Placement Pick(Ray ray,int type,int turn)
        {
            var test = new Placement { Issue="Aim at an exposed face" };
            if (!Sim.OnFoot) return test;
            Vector3 previous=ray.origin;
            for (int i=1; i<=175; i++)
            {
                var point=ray.GetPoint(i*.04f);
                foreach (var ride in Rides)
                {
                    if ((ride.Body.Position-point).sqrMagnitude>ride.Radius*ride.Radius) continue;
                    var part=ride.At(point);
                    if (part==null) continue;
                    int3 cell=Cell(ride.Body.Local(point),.25f);
                    int3 normal=Cell(ride.Body.Local(previous),.25f)-cell;
                    if (math.csum(math.abs(normal))!=1) return test;
                    int3 size=GarageDesigns.Size(type,turn);
                    int3 min=cell+normal-math.select(new int3(0),size-1,normal<0);
                    var placed=new Fitting(type,min,size){ Turn=turn };
                    // Empty sockets snap back to their original location, including a lost wheel.
                    if (!placed.Structural)
                    {
                        var socket=ride.MissingSocket(type,ride.Body.Local(point));
                        if (socket!=null) { placed=socket; min=socket.Min; size=socket.Size; }
                    }
                    var issue=ride.Check(placed);
                    if (issue=="" && ride.Body.Velocity.sqrMagnitude>1) issue="Park before fitting";
                    if (issue=="" && Blocked(ride,placed)) issue="Blocked";
                    return new Placement { Ride=ride, Revision=ride.Revision, Prior=part, Next=placed,
                        Point=point, Free=ride.Body.Transform(placed.Center), Size=(float3)size*.25f,
                        Turn=ride.Body.Rotation, Issue=issue, Found=true };
                }
                if (Rocks.Solid(point))
                {
                    float c=Rocks.CellSize(point);
                    bool street=Rocks.Crossing.Solid(point);
                    var origin=street ? Rocks.Crossing.Position : Vector3.zero;
                    var a=Cell(point-origin,c);
                    var b=Cell(previous-origin,c);
                    if (math.all(a==b)) b=Cell(previous-origin-ray.direction*c,c);
                    Vector3 dest=((float3)b+.5f)*c;
                    dest+=origin;
                    string issue=type!=0 && type!=9 ? "Use a single cast or frame cell" :
                        Occupied(dest,null) || Rocks.Solid(dest) ? "Blocked" :
                        street && !Rocks.Crossing.CanAdd(dest) ? "Outside the deck" : "";
                    return new Placement { Point=point, Free=dest, StreetOrigin=street ? origin : null,
                        Size=Vector3.one*c, Turn=Quaternion.identity,
                        Next=new Fitting(type,b,new int3(1)){ Turn=turn }, Found=true, Revision=Rocks.Revision, Issue=issue };
                }
                previous=point;
            }
            return test;
        }

        static int3 Cell(Vector3 p,float size)=>(int3)math.floor((float3)p/size);

        // The pilot or another rig can move into a corner of a multi-cell
        // preview before the next fixed tick. Test the whole fitting again.
        bool Blocked(MotorPool ride,Fitting part)
        {
            for (int x=0;x<part.Size.x;x++)
            for (int y=0;y<part.Size.y;y++)
            for (int z=0;z<part.Size.z;z++)
            {
                Vector3 probe=((float3)(part.Min+new int3(x,y,z))+.5f)*VoxelShape.Cell;
                Vector3 centre=ride.Body.Transform(probe);
                if (Occupied(centre,ride) || Rocks.Solid(centre)) return true;
            }
            return false;
        }

        bool Occupied(Vector3 p,MotorPool ignore)
        {
            var delta=math.abs((float3)(p-Sim.Diver.Position-Vector3.up*.88f));
            if (math.all(delta<new float3(.49f,1.05f,.49f))) return true;
            foreach (var rig in Rides)
                if (rig!=ignore && (rig.Body.Position-p).sqrMagnitude<rig.Radius*rig.Radius && rig.At(p)!=null) return true;
            return false;
        }

        // A successful hall pull selects the same cell in free stock.
        // Return no selection for other edits, invalid previews or stale hits.
        internal int? Edit(Placement at,int action)
        {
            if (!at.Found || (action==1 && at.Issue!="")) { Sim.Say(at.Issue); return null; }
            if (at.StreetOrigin.HasValue)
            {
                var drift=Rocks.Crossing.Position-at.StreetOrigin.Value;
                at.Point+=drift;
                at.Free+=drift;
            }
            var ride=at.Ride;
            int? stock=null;
            bool ok;
            if (!Sim.OnFoot || (at.Point-Sim.Diver.Position).sqrMagnitude>70 ||
                (action==1 && (Occupied(at.Free,ride) || ride!=null && Blocked(ride,at.Next))))
                ok=false;
            else if (ride==null)
            {
                if (action<0) stock=Rocks.StockAt(at.Point);
                ok=action!=2 && at.Revision==Rocks.Revision &&
                    at.StreetOrigin.HasValue==Rocks.Crossing.Solid(at.Point) &&
                    Rocks.Edit(action<0 ? at.Point : at.Free,action<0 ? -1 : at.Next.Type,at.StreetOrigin.HasValue);
            }
            else if (ride.Body.Velocity.sqrMagnitude>1)
                ok=false;
            else if (action==2)
            {
                if (ride.Revision!=at.Revision || !ride.Parts.Contains(at.Prior))
                {
                    Sim.Say("Edit refused");
                    return null;
                }
                at.Prior.Health=at.Prior.Strength;
                ride.Revision++;
                ok=true;
            }
            else ok=ride.Change(at.Revision,at.Prior,action<0?null:at.Next,this);
            if (ok && ride!=null) Sim.WorkedOn(ride);
            Sim.Say(!ok ? "Edit refused" : ride==null ? "Surface updated" :
                ride.Name+"    /    "+Mathf.RoundToInt(ride.Shape.Mass)+" kg");
            return ok ? stock : null;
        }

        sealed class Chunk
        {
            internal Transform Root;
            internal Vector3 Position, Velocity, Spin;
            internal Quaternion Rotation;
            internal int Life = 720;
            internal float Radius;
        }
        readonly List<Chunk> debris = new List<Chunk>();
        internal int DebrisCount => debris.Count;
        internal Vector3 DebrisPosition(int index) => debris[index].Position;

        internal void Detach(MotorPool ride,List<Fitting> parts,Dictionary<Fitting,Transform> models)
        {
            if (debris.Count>=32) DropChunk(0);
            Vector3 centre=Vector3.zero;
            foreach (var p in parts) centre+=p.Center;
            centre/=parts.Count;
            var pos=ride.Body.Transform(centre);
            var chunk=new Chunk { Position=pos,Velocity=ride.VelocityAt(pos), Spin=ride.Body.AngularVelocity,
                Rotation=ride.Body.Rotation };
            if (ride.Root) chunk.Root=new GameObject("Sheared section").transform;
            foreach (var p in parts)
            {
                chunk.Radius=Mathf.Max(chunk.Radius,(p.Center-centre).magnitude+.125f*math.cmin(p.Size));
                if (chunk.Root==null) continue;
                var piece=UnityEngine.Object.Instantiate(models[p],chunk.Root,false);
                piece.localPosition=p.Center-centre;
            }
            chunk.Radius=Mathf.Min(1.2f,chunk.Radius);
            debris.Add(chunk);
        }

        void Detached(Vector3 centre,Vector3 size)
        {
            if (debris.Count>=32) DropChunk(0);
            var chunk=new Chunk { Position=centre, Rotation=Quaternion.identity, Spin=new Vector3(.43f,.17f,.29f),
                Velocity=Vector3.down, Radius=Mathf.Min(2,size.y*.5f) };
            if (library!=null)
            {
                chunk.Root=library.Show("far0",null,centre,1);
                chunk.Root.localScale=size*4;
            }
            debris.Add(chunk);
        }

        void StepChunks()
        {
            const float dt=DriveSimulation.TickDelta;
            for (int i=debris.Count-1;i>=0;i--)
            {
                var chunk=debris[i];
                if (--chunk.Life<=0) { DropChunk(i); continue; }
                chunk.Velocity.y-=19.1f*dt;
                var next=chunk.Position+chunk.Velocity*dt;
                if (Rocks.Sample(next+Vector3.up*(chunk.Radius+.2f),2*chunk.Radius+1.2f,out var hit)
                    && next.y-hit.Point.y<chunk.Radius)
                {
                    next.y=hit.Point.y+chunk.Radius;
                    chunk.Velocity=Vector3.Reflect(chunk.Velocity,hit.Normal)*.44f;
                    chunk.Spin*=.62f;
                }
                else if (Rocks.Solid(next)) { next=chunk.Position; chunk.Velocity*=-.32f; }
                chunk.Position=next;
                chunk.Rotation=Quaternion.Euler(chunk.Spin*(Mathf.Rad2Deg*dt))*chunk.Rotation;
                if (chunk.Root) chunk.Root.SetPositionAndRotation(next,chunk.Rotation);
            }
        }

        void DropChunk(int i)
        {
            if (debris[i].Root) UnityEngine.Object.Destroy(debris[i].Root.gameObject);
            debris.RemoveAt(i);
        }

        void ClearChunks() { while (debris.Count>0) DropChunk(0); }
    }
}

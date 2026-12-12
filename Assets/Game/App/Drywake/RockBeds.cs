using System.Collections.Generic;
using Unity.Mathematics;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. Join overlapping vertical runs before baking the cliff masks.
    /// Only groups connected by a face to a buried run can support a vault.</summary>
    internal sealed class RockBeds
    {
        sealed class Bed
        {
            internal int Low, High;
            internal bool Buried;
            internal Bed Parent, Next;
            internal int Count = 1;

            internal Bed Root()
            {
                var p = this;
                while (p.Parent != null)
                {
                    if (p.Parent.Parent != null) p.Parent = p.Parent.Parent;
                    p = p.Parent;
                }
                return p;
            }

            internal void Join(Bed adjacent)
            {
                Bed a = Root(), b = adjacent.Root();
                if (a == b) return;
                if (a.Count < b.Count) (a,b) = (b,a);
                b.Parent = a;
                a.Count += b.Count;
                a.Buried |= b.Buried;
            }
        }

        readonly Dictionary<int2,Bed> heads = new Dictionary<int2,Bed>();

        internal void Add(int x, int z, int low, int high)
        {
            if (high <= low) return;
            var key = new int2(x,z);
            heads.TryGetValue(key, out var old);
            // Successive strata usually touch. Join the run before allocating a node
            // so a 60 m mesa costs roughly one union/find node per column.
            if (old != null && low <= old.High && high >= old.Low)
            {
                old.Low = math.min(low,old.Low);
                old.High = math.max(high,old.High);
                return;
            }
            var bed = new Bed { Low = low, High = high, Next = old };
            heads[key] = bed;
        }

        void Connect(Bed bed, int2 key, int gap)
        {
            heads.TryGetValue(key, out var other);
            for (; other != null; other = other.Next)
                if (bed.High+gap > other.Low && bed.Low < other.High+gap) bed.Join(other);
        }

        internal void Bake(Badlands rocks)
        {
            foreach (var pair in heads)
            {
                int2 key = pair.Key;
                float ground = Sand.Bed((key.x+.5f)*.5f,(key.y+.5f)*.5f)*2;
                for (var bed = pair.Value; bed != null; bed = bed.Next)
                {
                    if (bed.Low <= ground) bed.Root().Buried = true;
                    if (bed.Next != null) Connect(bed,key,1);
                    Connect(bed,key+new int2(1,0),0);
                    Connect(bed,key+new int2(0,1),0);
                }
            }
            foreach (var pair in heads)
                for (var bed = pair.Value; bed != null; bed = bed.Next)
                    if (bed.Root().Buried) rocks.Column(pair.Key.x,pair.Key.y,bed.Low,bed.High);
            heads.Clear();
        }
    }
}

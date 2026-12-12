using Unity.Mathematics;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5.4. A ring of seeded, sub-cell gravel patches over the current solid
    /// surface. Excavation retires their previous attachments before the next frame.</summary>
    internal sealed class GroundLitter : System.IDisposable
    {
        const int Side = 7, Span = 16, Stones = 76, Chips = 684;
        readonly bool[] detailed = new bool[Side*Side];
        readonly Mesh[] tiles = new Mesh[Side*Side];
        readonly int2[] keys = new int2[Side*Side];
        readonly Vector3[] points = new Vector3[(Stones+Chips)*20];
        readonly Color32[] colors = new Color32[(Stones+Chips)*20];
        readonly int[] indices = new int[(Stones+Chips)*30];
        readonly GameObject root;
        uint previous;
        int2 tile = new int2(int.MinValue);
        int count;

        internal GroundLitter(Transform parent,Material material)
        {
            root = new GameObject("Scree");
            root.transform.SetParent(parent,false);
            for (int i = 0; i < tiles.Length; ++i)
            {
                var piece = new GameObject("Pebbles");
                piece.transform.SetParent(root.transform,false);
                tiles[i] = new Mesh();
                piece.AddComponent<MeshFilter>().sharedMesh = tiles[i];
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                keys[i] = tile;
            }
            for (int i=0; i<(Stones+Chips)*5; ++i)
            {
                int k = i*6, j = i*4;
                indices[k] = j;
                indices[k+1] = j+1;
                indices[k+2] = j+2;
                indices[k+3] = j;
                indices[k+4] = j+2;
                indices[k+5] = j+3;
            }
        }

        internal void Update(Badlands world,Vector3 viewer)
        {
            var next = new int2(FloorToInt(viewer.x/Span),FloorToInt(viewer.z/Span));
            if (math.all(next == tile) && previous == world.Revision) return;
            tile = next;
            for (int x = tile.x-Side/2; x <= tile.x+Side/2; ++x)
            for (int z = tile.y-Side/2; z <= tile.y+Side/2; ++z)
            {
                int i = ((x%Side+Side)%Side)+Side*((z%Side+Side)%Side);
                int2 key = new int2(x,z);
                // Keep the coarse layer across the full ring. Only nine tiles need
                // the extra two to three thumb-sized chips per square metre.
                bool near = Abs(x-tile.x)<=1 && Abs(z-tile.y)<=1;
                if (math.all(keys[i] == key) && previous == world.Revision && near == detailed[i]) continue;
                detailed[i] = near;
                keys[i] = key;
                Rebuild(tiles[i],key,world,near);
            }
            previous = world.Revision;
        }

        // math.hash(int3) advances by a fixed stride within each tile. Diffuse
        // adjacent indices before splitting the bits into two positions and a pose.
        static uint Scatter(int2 key,int index)
        {
            unchecked
            {
                uint bits = math.hash(new int3(key,index));
                bits = (bits^(bits>>16))*0x7feb352du;
                bits = (bits^(bits>>15))*0x846ca68bu;
                return bits^(bits>>16);
            }
        }

        void Rebuild(Mesh mesh,int2 key,Badlands world,bool near)
        {
            count = 0;
            int limit = near ? Stones+Chips : Stones;
            for (int i = 0; i < limit; ++i)
            {
                uint hash = Scatter(key,i);
                float x = (key.x+(hash&1023u)/1024f)*Span;
                float z = (key.y+((hash>>10)&1023u)/1024f)*Span;
                var probe = new Vector3(x,world.UncutHeight(x,z)+1.3f,z);
                if (!world.Sample(probe,3,out var support) || world.Solid(support.Point+Vector3.up*.14f) ||
                    support.Surface == GroundSurface.Metal || support.Surface == GroundSurface.Brine) continue;
                // The trafficked lane and the salt pan carry less loose grit.
                bool salt = support.Surface == GroundSurface.Salt;
                bool packed = support.Surface == GroundSurface.Hardpack;
                if (i>=Stones && (salt || packed) && i%4!=1) continue;
                float yaw = (hash>>23)*.0123f;
                float size = (hash>>20 & 7u)/7f;
                // Wind sorts the flakes into loose streaks. Keep the same seed,
                // angle and footprint for distant rocks as a tile changes detail.
                bool flake = i>=Stones;
                float scour = .91f+.41f*Sin(3*x+1.84f*z+.6f*Sin(.66f*z));
                float scale = flake ? scour*(.009f+.040f*size) : .016f+.131f*size*size;
                if (salt) scale *= .53f;
                if (packed) scale *= .7f;
                Vector3 a = Vector3.ProjectOnPlane(new Vector3(Sin(yaw),0,Cos(yaw)),support.Normal).normalized*scale;
                Vector3 b = Vector3.Cross(support.Normal,a)*(flake ? .84f : .59f);
                Vector3 q = support.Point-support.Normal*(scale*.17f);
                Vector3 r = q+support.Normal*(scale*(flake ? .87f : .69f));
                Color32 tint = i%3 == 0 ? new Color32(186,83,48,6) :
                    i%3 == 1 ? new Color32(133,60,37,6) : new Color32(241,169,81,6);
                if (flake && i%4==0) tint = new Color32(99,58,39,6);
                if (salt) tint = i%3 == 0 ? new Color32(164,129,106,6) : new Color32(236,221,184,6);
                Quad(r-a-b,r+a-b,r+a+b,r-a+b,tint);
                Quad(q-a+b,r-a+b,r+a+b,q+a+b,tint);
                Quad(q+a-b,r+a-b,r-a-b,q-a-b,tint);
                Quad(q-a-b,r-a-b,r-a+b,q-a+b,tint);
                Quad(q+a+b,r+a+b,r+a-b,q+a-b,tint);
            }
            mesh.Clear();
            if (count == 0) return;
            mesh.SetVertices(points,0,count);
            mesh.SetColors(colors,0,count);
            mesh.SetTriangles(indices,0,count*3/2,0);
            mesh.RecalculateNormals();
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint)
        {
            points[count] = a;
            points[count+1] = b;
            points[count+2] = c;
            points[count+3] = d;
            for (int j = 0; j < 4; ++j) colors[count++] = tint;
        }

        public void Dispose()
        {
            foreach (var mesh in tiles) if (mesh) UnityEngine.Object.Destroy(mesh);
            if (root) UnityEngine.Object.Destroy(root);
        }
    }
}

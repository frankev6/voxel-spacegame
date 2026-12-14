using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §§3.2,5.3. A continuous cap over packed sediment. On first excavation
    /// a patch becomes ordinary half-metre solids down to bedrock, and its cap is retired.</summary>
    internal sealed class Sand : IDisposable
    {
        internal const int Bedrock = -64;
        internal const byte Crust = 255;
        const int Side = 64, Step = 2;
        readonly Dictionary<Vector2Int, Mesh> tiles = new Dictionary<Vector2Int, Mesh>();
        readonly HashSet<int2> quarried = new HashSet<int2>();
        readonly HashSet<Vector2Int> changed = new HashSet<Vector2Int>();
        readonly List<Vector3> skirts = new List<Vector3>();
        readonly Material material;
        readonly Transform root;
        readonly float[] heights;
        readonly VoxelBank bank;
        internal VoxelBank Bank => bank;

        internal Sand(Transform parent = null, Material surface = null)
        {
            material = surface;
            root = parent;
            bank = new VoxelBank(parent,surface,2);
            if (material == null) return;
            heights = new float[1025*1729];
            for (int z = -512; z <= 1216; ++z)
            for (int x = -512; x <= 512; ++x)
                heights[(z+512)*1025+x+512] = Bed(x*Step,z*Step);
            for (int z = -8; z < 19; ++z)
            for (int x = -8; x < 8; ++x) UpdateTile(new Vector2Int(x,z));
        }

        static float Ease(float start,float end,float value)
        {
            float t = Clamp01((value-start)/(end-start));
            return t*t*(3-2*t);
        }

        static float Salt(float x,float z) =>
            Ease(172,367,z-.21f*x+21*Sin(.019f*x))*(1-Ease(141,345,x));
        // One datum for the floating pads, water mesh and wheel spray. The cap
        // stays solid under the water and can still be excavated independently.
        internal const float WaterLevel = 0;
        internal const float MaxDepth = .56f;
        internal static float Brine(float x,float z) => Channel(x,z,out _);

        internal static float Rushes(float x,float z)
        {
            if (x>54 || z<41 || z>699 || x< -366) return 0;
            float water=Channel(x,z,out float shore);
            if (shore<.55f || water>.62f) return 0;
            float tufts = .49f+.24f*Sin(.33f*z+.63f*x)+.18f*Sin(.89f*z-.45f*x)+.21f*Sin(.15f*x);
            return Ease(.55f,.96f,shore)*(1-Ease(.33f,.62f,water))*Ease(.21f,.64f,tufts);
        }

        static float Channel(float x,float z,out float shore)
        {
            shore = 0;
            if (z < 23 || x > 435) return 0;
            float line = 1.8f*Sin(.19f*x+.087f*z)+.85f*Sin(.18f*z-.26f*x);
            float strand = Abs(z-505-38*Sin(.014f*x)+line);
            float river = Abs(x+228-46*Sin(.011f*z)-line);
            float slip = Abs(x+35+.46f*(z-22))+Max(0,Abs(z-94)-60);
            float end = 1-Ease(530,662,Abs(x+257));
            float brook = Ease(113,233,z)*(1-Ease(740,790,z));
            // The waterline sits on a shallow shelf. Taper into the rolling
            // pan on either side so a crossing doesn't become a jump.
            shore = Max((1-Ease(13,31,slip))*Ease(23,36,z),
                Max((1-Ease(29,63,strand))*(1-Ease(615,688,Abs(x+257))),
                    (1-Ease(27,46,river))*Ease(108,161,z)*(1-Ease(774,818,z))));
            return Max((1-Ease(4,12,slip))*Ease(23,54,z),
                Max((1-Ease(12,28,strand))*end,(1-Ease(11,26,river))*brook));
        }
        static float Pack(float x,float z)
        {
            float hall = 1-Ease(52,94,Max(Abs(x),Abs(z)));
            float road = 1-Ease(5,14,Abs(x));
            float rim = 1-Ease(6,23,Abs(Max(Abs(x),Abs(z))-790));
            float quarry = 1-Ease(7,19,Abs(z+64+44*Sin(x*.013f)));
            return Max(Max(rim,hall),Max(road*(1-Ease(286,352,z)),quarry));
        }

        // Root beds retain a little moisture on the dry side of the channel.
        // The packed mask stays well below the .5 crossing for physical water.
        internal static Color32 Coating(float x,float z) =>
            new Color32((byte)(255*Pack(x,z)),(byte)(255*Salt(x,z)),
                (byte)(255*Max(Brine(x,z),.18f*Rushes(x,z))),5);

        internal static GroundSurface Surface(float x,float z) =>
            Brine(x,z) > .5f ? GroundSurface.Brine : Salt(x,z) > .5f ? GroundSurface.Salt :
            Pack(x,z) > .5f ? GroundSurface.Hardpack : GroundSurface.Sand;

        internal static float Bed(float x,float z)
        {
            float edge = Max(Abs(x),Abs(z));
            if(z>=840) return Sounding.Grade(x,z,0);
            if (edge <= 52 && (x > -26 || z < 30)) return Foundation(x,z);
            float phase = .029f*x+.012f*z+.72f*Sin(.021f*z)+.47f*Sin(.013f*x-.024f*z);
            float crest = Sin(phase)-.28f*Sin(2*phase)+.09f*Sin(3*phase);
            float swell = Sin(.011f*x-.017f*z)+.55f*Cos(.014f*z+.007f*x);
            float dune = Ease(80,430,x);
            float h = (7+11*dune)*crest + (8+5*dune)*swell + 17*dune;
            // Fold a low pass around the banked wind bowl, with a return through its west saddle.
            float radius = Sqrt((x-479)*(x-479)+(z-95)*(z-95));
            float bank = 12+19*Ease(42,136,radius)-14*(1-Ease(13,46,Abs(z-95)))*(1-Ease(390,488,x));
            h = Lerp(h,bank,1-Ease(127,226,radius));
            float gorge = Abs(x-Basin.Gorge(z));
            float relief = -34+31*Ease(31,87,gorge)+48*Ease(105,139,gorge);
            h = Lerp(h,relief+2*swell,(1-Ease(165,276,gorge))*(1-Ease(178,363,Abs(z+352))));
            h = Basin.Shelf(x,z,h);
            // Graded shoulders of the outside lap, then a steep slip face at the boundary.
            h = Lerp(h,6+5*swell,1-Ease(15,107,Abs(edge-790)));
            h = Basin.HighRoad(x,z,h);
            h = Lerp(h,1.4f*Sin(.011f*z)-1.4f,Salt(x,z));
            float haul = Abs(Sqrt((x-109)*(x-109)+Pow(Max(0,Abs(z-20)-82),2))-55);
            h = Lerp(h,0,1-Ease(12,52,haul));
            // Clear crossing under the bore and a level approach to its upper road.
            float crossing = Max(Abs(x)-177,Abs(z-260)-48);
            h = Lerp(h,0,1-Ease(0,42,crossing));
            float track = 1.3f*Sin(z*.061f)+2*Sin(z*.019f)+.15f*Sin(z*.16f);
            h = Lerp(h,track,(1-Ease(12,41,Abs(x)))*(1-Ease(170,213,z))*Ease(0,32,z));
            float ramp = Max(0,z-86);
            h += Min(10,.0054f*ramp*ramp)*(1-Ease(129,141,z))*(1-Ease(6,10.5f,Abs(x)));
            // A falling catch slope lines up with a normal-throttle launch. A shallow or
            // diagonal attempt can still hit the trough or miss off either shoulder.
            h += 9*Ease(142,157,z)*(1-Ease(160,215,z))*(1-Ease(10,20,Abs(x)));
            // Grade both landings into the approaches to the arch shelf.
            float easternToe=Max(Abs(x-27)-6,Abs(z-182)-22);
            h*=Ease(0,18,easternToe);
            h *= Ease(66,127,edge);
            float water = Channel(x,z,out float shore);
            if (shore>0)
            {
                float riffle = .074f*Sin(.42f*x+.13f*z)+.041f*Sin(.39f*z-.22f*x);
                float bed = WaterLevel+(.5f-water)*(.85f+.18f*Sin(.093f*z+.054f*x)+riffle);
                // Keep the steel causeway approach below its deck.
                float pier = (1-Ease(2,9,Abs(z-485)))*(1-Ease(64,75,Abs(x+248)));
                bed = Min(bed,Lerp(1,.12f,pier));
                h = Lerp(h,Max(WaterLevel-MaxDepth,bed),shore);
            }
            h = MarketWalk.Grade(x,z,h);
            float rim=108+16*crest+11*swell;
            // A saddle in the far southern wall leaves a wedge of daylight
            // under the freight arch. The grade still turns back above the lap.
            if (z< -858 && x>96 && x<440)
            {
                float saddle=Ease(96,198,x)*(1-Ease(338,440,x));
                rim=Lerp(rim,Max(38,68+7*crest+5*swell-h),saddle);
            }
            return Sounding.Grade(x,z,BoneChoir.Grade(x,z,h)+rim*Ease(858,1018,edge));
        }

        static float Foundation(float x,float z)
        {
            float h = -.5f*(1-Ease(24,26,Abs(x)))*(1-Ease(25,27,Abs(z+7)));
            if (x >= -16 && x <= -12 && z >= 4 && z <= 18) h = -2.5f;
            // A short compression dip on the way out of the side gate.
            if (x > 29 && Abs(z+11) < 6) h -= .8f*Ease(0,5,5-Abs(x-46))*(1-Ease(3,6,Abs(z+11)));
            return h;
        }

        float Vertex(int x,int z) =>
            heights != null && Abs(x)<=512 && z>=-512 && z<=1216 ? heights[(z+512)*1025+x+512] : Bed(x*Step,z*Step);

        internal bool Converted(float x,float z) => quarried.Count != 0 &&
            quarried.Contains(new int2(FloorToInt(x/Step),FloorToInt(z/Step)));

        internal float Cap(float x,float z,out Vector3 normal)
        {
            int i = FloorToInt(x/Step), j = FloorToInt(z/Step);
            float a = Vertex(i,j), b = Vertex(i+1,j), c = Vertex(i,j+1), d = Vertex(i+1,j+1);
            x = x/Step-i;
            z = z/Step-j;
            if (x+z <= 1)
            {
                normal = new Vector3(a-b,Step,a-c).normalized;
                return a*(1-x-z)+b*x+c*z;
            }
            normal = new Vector3(c-d,Step,b-d).normalized;
            return d*(x+z-1)+b*(1-z)+c*(1-x);
        }

        internal float Height(float x,float z)
        {
            float top = Cap(x,z,out _);
            if (!Converted(x,z)) return top;
            return bank.Top(new Vector3(x,top+.5f,z),top+1-Sounding.Bedrock(z),out float y) ? y : Sounding.Bedrock(z);
        }

        // Keep a border of untouched, materialised cells at each incision so the walls of a
        // tunnel are closed, even when it crosses a terrain tile or the edge of a previous cut.
        internal void Expose(Vector3 centre,float radius)
        {
            changed.Clear();
            for (int z = FloorToInt((centre.z-radius)/Step)-1; z <= FloorToInt((centre.z+radius)/Step)+1; ++z)
            for (int x = FloorToInt((centre.x-radius)/Step)-1; x <= FloorToInt((centre.x+radius)/Step)+1; ++x)
            {
                var patch = new int2(x,z);
                if (quarried.Contains(patch)) continue;
                if (Max(Max(Vertex(x,z),Vertex(x+1,z)),Max(Vertex(x,z+1),Vertex(x+1,z+1))) < centre.y-radius-.5f) continue;
                quarried.Add(patch);
                changed.Add(new Vector2Int(x>>6,z>>6));
                // A neighbour across a tile boundary may own an old skirt here.
                if ((x&63)==0 && quarried.Contains(new int2(x-1,z))) changed.Add(new Vector2Int((x-1)>>6,z>>6));
                if ((x&63)==63 && quarried.Contains(new int2(x+1,z))) changed.Add(new Vector2Int((x+1)>>6,z>>6));
                if ((z&63)==0 && quarried.Contains(new int2(x,z-1))) changed.Add(new Vector2Int(x>>6,(z-1)>>6));
                if ((z&63)==63 && quarried.Contains(new int2(x,z+1))) changed.Add(new Vector2Int(x>>6,(z+1)>>6));
                for (int i = x*4; i < x*4+4; ++i)
                for (int j = z*4; j < z*4+4; ++j)
                {
                    float h = Cap((i+.5f)*.5f,(j+.5f)*.5f,out _);
                    // Materialising the border of an incision must preserve the existing
                    // tyre surface and its colour. Only newly exposed rock should be bare.
                    int top = RoundToInt(h*2);
                    bank.Column(i,j,Sounding.Bedrock(j*.5f)*2,top-1);
                    bank.Column(i,j,top-1,top,Crust);
                }
            }
            if (material != null) foreach (var key in changed) UpdateTile(key);
        }

        internal void Cut(Vector3 centre)
        {
            Expose(centre,2.35f);
            bank.Excavate(centre,2.35f,new List<int3>());
            bank.Flush();
        }

        // The smooth cap ends at the first converted column. Where it is higher
        // than the rounded column, close the gap facing into the excavation.
        // The voxel mesh already supplies the opposite face on an uphill step.
        internal void Skirt(int2 patch,int2 outward,List<Vector3> points)
        {
            if (quarried.Contains(patch+outward)) return;
            var normal = new Vector3(outward.x,0,outward.y);
            var along = new Vector3(outward.y,0,-outward.x);
            var start = new Vector3(patch.x*Step+1,0,patch.y*Step+1)+normal-along;
            for (int i=0;i<4;i++)
            {
                Vector3 a = start+along*(i*.5f), b = a+along*.5f;
                Vector3 inside = (a+b)*.5f-normal*.25f;
                float y = .5f*RoundToInt(Cap(inside.x,inside.z,out _)*2);
                a.y = Cap(a.x,a.z,out _);
                b.y = Cap(b.x,b.z,out _);
                if (Max(a.y,b.y)<=y || bank.Solid(inside+Vector3.up*(y+.25f))) continue;
                // Clip a crossing segment at the height of the voxel top.
                if (a.y<y) { a=Vector3.Lerp(a,b,(y-a.y)/(b.y-a.y)); a.y=y; }
                if (b.y<y) { b=Vector3.Lerp(b,a,(y-b.y)/(a.y-b.y)); b.y=y; }
                var bottom = new Vector3(a.x,y,a.z);
                if (a.y>y) { points.Add(a); points.Add(b); points.Add(bottom); }
                if (b.y>y) { points.Add(bottom); points.Add(b); points.Add(new Vector3(b.x,y,b.z)); }
            }
        }

        void UpdateTile(Vector2Int key)
        {
            if (!tiles.TryGetValue(key,out var mesh))
            {
                var tile = new GameObject("Slip face");
                tile.transform.SetParent(root,false);
                mesh = new Mesh();
                tiles.Add(key,mesh);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                tile.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            const int Width = Side+1;
            var p = new Vector3[Width*Width];
            var c = new Color32[p.Length];
            var t = new int[Side*Side*6];
            int face = 0;
            skirts.Clear();
            for (int z = 0; z <= Side; z++)
            for (int x = 0; x <= Side; x++)
            {
                int i = x+Side*key.x, j = z+Side*key.y, k = x+Width*z;
                float u = Step*i, v = Step*j;
                p[k] = new Vector3(u,Vertex(i,j),v);
                c[k] = Coating(u,v);
                if (z == Side || x == Side) continue;
                var patch = new int2(i,j);
                if (quarried.Contains(patch))
                {
                    Skirt(patch,new int2(-1,0),skirts);
                    Skirt(patch,new int2(1,0),skirts);
                    Skirt(patch,new int2(0,-1),skirts);
                    Skirt(patch,new int2(0,1),skirts);
                    continue;
                }
                t[face++] = k; t[face++] = k+Width; t[face++] = k+1;
                t[face++] = k+1; t[face++] = k+Width; t[face++] = k+Width+1;
            }
            if (skirts.Count>0)
            {
                int first = p.Length;
                Array.Resize(ref p,first+skirts.Count);
                Array.Resize(ref c,p.Length);
                Array.Resize(ref t,face+skirts.Count);
                foreach (var point in skirts)
                {
                    p[first] = point;
                    c[first] = Coating(point.x,point.z);
                    t[face++] = first++;
                }
            }
            mesh.Clear();
            if (p.Length>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = p;
            mesh.colors32 = c;
            mesh.SetTriangles(t,0,face,0);
            mesh.RecalculateNormals();
        }

        public void Dispose()
        {
            bank.Dispose();
            foreach (var mesh in tiles.Values) UnityEngine.Object.Destroy(mesh);
        }
    }
}

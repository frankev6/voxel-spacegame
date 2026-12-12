using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.App.Drywake
{
    // The workshop can add more axles than any production chassis has.
    // Interleave the machines so growing one trail never aliases a neighbour.
    internal sealed class ContactHistory<T> where T : struct
    {
        T[] entries=new T[8*GarageDesigns.Count];

        internal ref T At(int design,int patch)
        {
            int slot=patch*GarageDesigns.Count+design;
            if (slot>=entries.Length) Array.Resize(ref entries,Math.Max(slot+1,entries.Length*2));
            return ref entries[slot];
        }
    }

    /// <summary>SPEC-94 §5.4. Persistent world-space tread segments in one fixed-size ring.
    /// Each footprint follows its own tyre and stops on a missing or unloaded contact.</summary>
    internal sealed class TreadMarks : IDisposable
    {
        const int Capacity = 3072;
        struct Trace
        {
            public Vector3 Point, Right;
            public int Tick;
            public float Phase;
            public Fitting Part;
            public GroundSurface Surface;
        }

        readonly ContactHistory<Trace> traces = new();
        readonly Vector3[] points = new Vector3[4*Capacity];
        readonly Color32[] tones = new Color32[4*Capacity];
        readonly Vector2[] uvs = new Vector2[4*Capacity];
        readonly Material material;
        readonly Mesh mesh;
        readonly GameObject root;
        uint revision;
        readonly int[] born = new int[Capacity];
        readonly byte[] strength = new byte[Capacity];
        int cursor, tickNow, lastFade;
        bool changed;

        internal TreadMarks(Material dust)
        {
            var faces = new int[6*Capacity];
            for (int i = 0; i < Capacity; ++i)
            {
                int f = 6*i, v = 4*i;
                faces[f] = v;
                faces[f+1] = v+2;
                faces[f+2] = v+1;
                faces[f+3] = v+1;
                faces[f+4] = v+2;
                faces[f+5] = v+3;
            }
            root = new GameObject("Wheel impressions");
            material = new Material(dust) { renderQueue = (int)RenderQueue.Transparent-50 };
            material.SetFloat("_Print",2);
            mesh = new Mesh { vertices=points, colors32=tones, uv=uvs, triangles=faces };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = root.AddComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.sharedMaterial = material;
        }

        internal void Roll(int tick,int design,int patch,WheelContact c,DriveBody body)
        {
            tickNow = tick;
            ref var trace = ref traces.At(design,patch);
            if (c.Hover || c.OnVehicle || !c.Grounded || c.Load <= 0 || c.Surface == GroundSurface.Brine ||
                (c.Surface == GroundSurface.Metal && c.Slip<1.5f))
            {
                trace = default;
                return;
            }
            Vector3 p = c.Point+c.Normal*.024f;
            Vector3 lateral = body.Rotation*Quaternion.Euler(0,c.Steer,0)*Vector3.right;
            Vector3 right = Vector3.ProjectOnPlane(lateral,c.Normal).normalized*(c.Width*.44f);
            float distance = (p-trace.Point).magnitude;
            float phase = 0;
            if (trace.Part == c.Part && tick-trace.Tick <= 15 && trace.Surface == c.Surface)
            {
                if (distance < .22f) return;
                if (distance < 3.1f)
                {
                    // Split the tread along its central groove. Both shoulders
                    // advance with road distance, so seams survive uneven frames.
                    float stride = distance / Mathf.Max(.72f, c.Radius*1.55f);
                    phase = Mathf.Repeat(trace.Phase + stride, 1f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Loose patches are fixed in the road, not the tyre's frame.
                        float patch = Mathf.PerlinNoise(53f + p.x*1.7f + side, 17f + p.z*1.7f);
                        float wear = Mathf.SmoothStep(.1f, 1f, Mathf.InverseLerp(.27f,.62f,patch));
                        float load = Mathf.Clamp(55+21*c.Load+10*c.Slip,45,165);
                        int i = cursor*4;
                        byte opacity = (byte)(load*wear);
                        strength[cursor] = opacity;
                        born[cursor] = tick;
                        cursor = (cursor+1)%Capacity;
                        float edge = .78f+patch*.32f;
                        float a = side < 0 ? -edge : .06f;
                        float b = side < 0 ? -.06f : edge;
                        points[i] = trace.Point+trace.Right*a;
                        points[i+1] = trace.Point+trace.Right*b;
                        points[i+2] = p+right*a;
                        points[i+3] = p+right*b;
                        float y = trace.Phase + (side < 0 ? .051f : 0);
                        uvs[i] = new Vector2(a*.5f+.5f,y);
                        uvs[i+1] = new Vector2(b*.5f+.5f,y);
                        uvs[i+2] = new Vector2(a*.5f+.5f,y+stride);
                        uvs[i+3] = new Vector2(b*.5f+.5f,y+stride);
                        var tone = c.Surface == GroundSurface.Salt ? new Color32(134,136,152,opacity)
                            : new Color32(125,63,39,opacity);
                        for (int j = 0; j < 4; ++j) tones[i+j] = tone;
                    }
                    changed = true;
                }
            }
            trace = new Trace { Point=p, Right=right, Phase=phase, Tick=tick, Part=c.Part, Surface=c.Surface };
        }

        internal void Flush(Badlands world)
        {
            if (tickNow-lastFade >= 8)
            {
                lastFade = tickNow;
                for (int i = 0; i < Capacity; i++)
                {
                    if (strength[i] == 0) continue;
                    byte alpha = (byte)(strength[i]*Mathf.Clamp01((960f-(tickNow-born[i]))/660f));
                    if (alpha == tones[i*4].a) continue;
                    for (int j = 0; j < 4; j++) tones[i*4+j].a = alpha;
                    if (alpha == 0) strength[i] = 0;
                    changed = true;
                }
            }
            if (revision != world.Revision)
            {
                revision = world.Revision;
                // A severed support can be much farther away than the cut radius.
                for (int i = 0; i < points.Length; i += 4)
                {
                    if (tones[i].a == 0) continue;
                    var p = (points[i]+points[i+3])*.5f;
                    if (world.Sample(p+Vector3.up*.12f,.34f,out _)) continue;
                    strength[i/4] = 0;
                    for (int j = 0; j < 4; ++j) tones[i+j] = default;
                    changed = true;
                }
            }
            if (!changed) return;
            mesh.vertices = points;
            mesh.colors32 = tones;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
            changed = false;
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root);
            if (mesh) UnityEngine.Object.Destroy(mesh);
            if (material) UnityEngine.Object.Destroy(material);
        }
    }
}

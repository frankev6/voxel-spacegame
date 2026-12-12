using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5.4. Persistent world-space tread segments in one fixed-size ring.
    /// Each footprint follows its own tyre and stops on a missing or unloaded contact.</summary>
    internal sealed class TreadMarks : IDisposable
    {
        const int Capacity = 1536;
        struct Trace
        {
            public Vector3 Point, Right;
            public int Tick;
            public Fitting Part;
            public GroundSurface Surface;
        }

        readonly Trace[] traces = new Trace[160];
        readonly Vector3[] points = new Vector3[4*Capacity];
        readonly Color32[] tones = new Color32[4*Capacity];
        readonly Vector2[] uvs = new Vector2[4*Capacity];
        readonly Material material;
        readonly Mesh mesh;
        readonly GameObject root;
        uint revision;
        int cursor;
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

        internal void Roll(int tick,int slot,WheelContact c,DriveBody body)
        {
            if (slot<0 || slot>=traces.Length) return;
            ref var trace = ref traces[slot];
            if (c.Hover || !c.Grounded || c.Load <= 0 || c.Surface == GroundSurface.Brine ||
                (c.Surface == GroundSurface.Metal && c.Slip<1.5f))
            {
                trace = default;
                return;
            }
            Vector3 p = c.Point+c.Normal*.024f;
            Vector3 lateral = body.Rotation*Quaternion.Euler(0,c.Steer,0)*Vector3.right;
            Vector3 right = Vector3.ProjectOnPlane(lateral,c.Normal).normalized*(c.Width*.44f);
            float distance = (p-trace.Point).magnitude;
            if (trace.Part == c.Part && tick-trace.Tick <= 15 && trace.Surface == c.Surface)
            {
                if (distance < .22f) return;
                if (distance < 3.1f)
                {
                    int i = cursor*4;
                    cursor = (cursor+1)%Capacity;
                    points[i] = trace.Point-trace.Right;
                    points[i+1] = trace.Point+trace.Right;
                    points[i+2] = p-right;
                    points[i+3] = p+right;
                    uvs[i] = Vector2.zero;
                    uvs[i+1] = Vector2.right;
                    uvs[i+2] = Vector2.up*distance;
                    uvs[i+3] = new Vector2(1,distance);
                    byte opacity = (byte)Mathf.Clamp(94+25*c.Load+8*c.Slip,76,188);
                    var tone = c.Surface == GroundSurface.Sand ? new Color32(98,48,29,opacity)
                        : new Color32(50,36,46,opacity);
                    for (int j = 0; j < 4; ++j) tones[i+j] = tone;
                    changed = true;
                }
            }
            trace = new Trace { Point=p, Right=right, Tick=tick, Part=c.Part, Surface=c.Surface };
        }

        internal void Flush(Badlands world)
        {
            if (revision != world.Revision)
            {
                revision = world.Revision;
                // A severed support can be much farther away than the cut radius.
                for (int i = 0; i < points.Length; i += 4)
                {
                    if (tones[i].a == 0) continue;
                    var p = (points[i]+points[i+3])*.5f;
                    if (world.Sample(p+Vector3.up*.12f,.34f,out _)) continue;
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

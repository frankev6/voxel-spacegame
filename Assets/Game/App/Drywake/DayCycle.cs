using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5.4. One sun, one moon and a continuous palette through dusk.
    /// Lighting is presentation time derived from the fixed tick, independent of frame rate.</summary>
    internal sealed class DayCycle : IDisposable
    {
        const int Period = 60*600;
        const int PreviewTicks = 60*4;
        readonly Light sun;
        readonly Mesh triangle;
        readonly Camera camera;
        readonly UniversalAdditionalCameraData cameraData;
        readonly Contours contours;
        readonly Material ink;
        float phase, destination;
        float? locked;
        int transition = -PreviewTicks;

        internal DayCycle(Light lightSource,Camera eye,Material dust)
        {
            sun = lightSource;
            camera = eye;
            cameraData = eye.GetUniversalAdditionalCameraData();
            cameraData.requiresDepthTexture = true;
            cameraData.requiresColorTexture = true;
            triangle = new Mesh {
                vertices = new[] { new Vector3(-1,-1,1),new Vector3(3,-1,1),new Vector3(-1,3,1) },
                triangles = new[] { 0,1,2 },
                colors = new[] { Color.white,Color.white,Color.white },
                uv = new[] { Vector2.zero,Vector2.right*2,Vector2.up*2 }
            };
            ink = new Material(dust) { renderQueue = (int)RenderQueue.Transparent-120 };
            ink.SetFloat("_Print",1);
            ink.SetFloat("_ZMode",(float)CompareFunction.Always);
            contours = new Contours(triangle,ink);
            RenderPipelineManager.beginCameraRendering += QueueInk;
            Render(0);
        }

        // Only this camera submits the pass. The driver can come and go without
        // modifying the shared renderer asset or applying ink to the UI or particles.
        void QueueInk(ScriptableRenderContext context,Camera eye)
        {
            if (eye == camera) cameraData.scriptableRenderer.EnqueuePass(contours);
        }

        sealed class Contours : ScriptableRenderPass
        {
            sealed class Stroke
            {
                internal Mesh Triangle;
                internal Material Ink;
            }

            readonly Mesh triangle;
            readonly Material ink;

            internal Contours(Mesh mesh,Material coating)
            {
                triangle = mesh;
                ink = coating;
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
            }

            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frameData)
            {
                var targets = frameData.Get<UniversalResourceData>();
                using var pass = graph.AddRasterRenderPass<Stroke>("Ink and Iron contours",out var data);
                data.Triangle = triangle;
                data.Ink = ink;
                pass.UseTexture(targets.cameraDepthTexture);
                pass.UseTexture(targets.cameraOpaqueTexture);
                pass.SetRenderAttachment(targets.activeColorTexture,0,AccessFlags.Write);
                pass.SetRenderFunc(static (Stroke stroke,RasterGraphContext context) =>
                    context.cmd.DrawMesh(stroke.Triangle,Matrix4x4.identity,stroke.Ink,0,0));
            }
        }

        float Phase(int tick)
        {
            if (locked.HasValue) return locked.Value;
            float t = (tick-transition)/(float)PreviewTicks;
            return Mathf.SmoothStep(phase,destination,Mathf.Clamp01(t)) + tick/(float)Period;
        }

        internal void SetTime(float fraction)
        {
            locked = Mathf.Repeat(fraction,1);
            Render(0);
        }

        internal void Toggle(int tick)
        {
            float now = Phase(tick);
            locked = null;
            phase = now-tick/(float)Period;
            float target = Mathf.Round(now*2)*.5f+.5f;
            destination = target-(tick+PreviewTicks)/(float)Period;
            transition = tick;
        }

        internal static Vector2 Weights(float cycles)
        {
            float arc = Mathf.Cos(cycles*2*Mathf.PI);
            float night = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.11f,-.48f,arc));
            float dusk = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.51f,Mathf.Abs(arc-.13f)));
            return new Vector2(night,dusk);
        }

        internal void Render(int tick)
        {
            float time = Phase(tick);
            var weights = Weights(time);
            float dawn = weights.y, night = weights.x;
            Vector3 set = Vector3.Lerp(new Vector3(.77f,.78f,.45f),new Vector3(.74f,.175f,-.65f),dawn);
            set = Vector3.Lerp(set,new Vector3(.42f,.66f,-.61f),night).normalized;
            var disc = Vector3.Lerp(new Vector3(.165f,.153f,-1),new Vector3(.113f,.106f,-1),dawn);
            disc = Vector3.Lerp(disc,new Vector3(-.087f,.175f,-1),night).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-set);
            Shader.SetGlobalVector("_Almanac",new Vector4(weights.x,weights.y,tick/60f,0));
            Shader.SetGlobalVector("_Daystar",disc);
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= QueueInk;
            if (triangle) UnityEngine.Object.Destroy(triangle);
            if (ink) UnityEngine.Object.Destroy(ink);
            Shader.SetGlobalVector("_Almanac",Vector4.zero);
        }
    }
}

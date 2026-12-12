using UnityEngine.Rendering.Universal;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5.4. Submit the contour pass only for a live Drywake camera.</summary>
    public sealed class DrywakeInk : ScriptableRendererFeature
    {
        public override void Create() { }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var eye=renderingData.cameraData.camera;
            var parent=eye.transform.parent;
            if (parent && parent.TryGetComponent<DrywakePlayer>(out var player))
                player.Lighting?.QueueInk(renderer,eye);
        }
    }
}

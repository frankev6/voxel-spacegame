using UnityEngine;
using UnityEngine.Rendering;

namespace Game.App.Drywake
{
    /// <summary>One reusable renderer, independent of the live rig, its mounts and collision.</summary>
    internal sealed class WorkshopGhost
    {
        readonly ModelLibrary art;
        readonly Transform parent;
        readonly MaterialPropertyBlock coating = new MaterialPropertyBlock();
        MeshRenderer renderer;
        MeshFilter filter;
        internal Transform Model => filter ? filter.transform : null;

        internal WorkshopGhost(ModelLibrary art, Transform parent)
        {
            this.art = art;
            this.parent = parent;
        }

        internal void Present(Placement at)
        {
            if (!at.Found)
            {
                if (filter && filter.gameObject.activeSelf) filter.gameObject.SetActive(false);
                return;
            }

            var part = at.Next;
            var key = GarageView.Model(at.Ride?.Design ?? -1, part);
            if (!filter)
            {
                var model = art.Show(key, parent, Vector3.zero);
                model.name = "Workshop preview";
                filter = model.GetComponent<MeshFilter>();
                renderer = model.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var mesh = art.Shape(key);
            if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
            var pose = filter.transform;

            // The fitted mesh is already in metres. Only terrain stock spans a
            // larger cell. For a socket, the snapped turn wins over the hotkey.
            var rig = at.Ride?.Root;
            var centre = rig ? rig.TransformPoint(part.Center) : at.Free;
            var basis = rig ? rig.rotation : at.Turn;
            pose.SetPositionAndRotation(centre, basis * GarageDesigns.Orientation(part));
            pose.localScale = at.Ride != null ? GarageView.ModelScale(part) :
                part.Type is 0 or 9 ? at.Size / VoxelShape.Cell : Vector3.one;

            coating.SetFloat("_Swatch", part.Paint);
            coating.SetFloat("_Recovered", at.Ride?.Enamel ?? 0);
            coating.SetFloat("_Placement", at.Issue == "" ? 1 : -1);
            renderer.SetPropertyBlock(coating);
            if (!pose.gameObject.activeSelf) pose.gameObject.SetActive(true);
        }
    }
}

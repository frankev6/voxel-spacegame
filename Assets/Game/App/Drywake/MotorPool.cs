using System;
using System.Collections.Generic;
using Game.Core.Components;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>One independent vehicle. Queries use committed grid space even when the view interpolates.</summary>
    internal sealed partial class MotorPool : IDisposable
    {
        internal readonly VoxelShape Shape = new VoxelShape(), Hull = new VoxelShape();
        internal readonly List<Fitting> Parts = new List<Fitting>();
        internal readonly DriveBody Body = new DriveBody();
        internal readonly PersistentId Id;
        internal Entity Entity;
        internal readonly int Design;
        internal readonly Transform Root;
        internal readonly DriveSuspension Motion;
        internal bool Cockpit;
        readonly GarageView view;
        readonly Dictionary<Fitting,Transform> models = new Dictionary<Fitting,Transform>();
        readonly ModelLibrary art;
        readonly List<Fitting> original;
        internal IReadOnlyList<Fitting> FactoryParts => original;
        internal int OriginalRadius { get; private set; }
        internal void PreviewOriginal(VoxelShape shape) => shape.Refit(original);
        internal int Radius, Quiet, HitDelay;
        internal uint Revision, LastInput;
        uint nextId;
        internal bool Sleeping => Quiet >= 90;
        internal string Name => GarageDesigns.Name(Design);
        internal Vector3 Centre => Body.Transform(Shape.Centre);
        internal Vector3 VelocityAt(Vector3 point) =>
            Body.Velocity + Vector3.Cross(Body.AngularVelocity,point-Centre);

        internal MotorPool(int design, List<Fitting> plan, ModelLibrary library=null)
        {
            Design = design;
            Id = new PersistentId((ulong)(design + 2));
            Motion = new DriveSuspension(design);
            art = library;
            original = plan;
            if (art != null)
            {
                Root = new GameObject(Name).transform;
                view = new GarageView(design,Root,art);
            }
            Restore();
            OriginalRadius=Radius;
            Place(Belfry.Pitch(design));
        }

        internal void Place(Pose pose,bool keepCharge=false)
        {
            Body.Position = pose.position;
            Body.Rotation = pose.rotation;
            Body.Yaw = pose.rotation.eulerAngles.y;
            Body.Velocity = Body.AngularVelocity = Vector3.zero;
            Body.Save();
            Motion.Reset(keepCharge);
            Wake();
        }

        internal void Restore()
        {
            while (Parts.Count > 0) Remove(Parts[Parts.Count-1]);
            foreach (var part in original)
                Add(new Fitting(part.Type,part.Min,part.Size) { Paint = part.Paint, Turn = part.Turn });
            Refit();
        }

        internal void Wake() => Quiet = 0;

        void Add(Fitting part)
        {
            part.Id = ++nextId;
            Parts.Add(part);
            if (art == null) return;
            var model = art.Show(view.Model(part), Root, part.Center, part.Paint);
            model.localRotation = Quaternion.Euler(0,part.Turn*90,0);
            models.Add(part,model);
            view.Add(part,model);
            if (Enamel!=0) Coat(model);
        }

        void Remove(Fitting part)
        {
            Parts.Remove(part);
            if (art == null) return;
            view.Remove(part);
            UnityEngine.Object.Destroy(models[part].gameObject);
            models.Remove(part);
        }

        void Refit()
        {
            Radius = 0;
            foreach (var part in Parts)
                Radius = Mathf.Max(Radius,Mathf.CeilToInt(part.Center.magnitude + .125f*math.length((float3)part.Size)));
            var previous = Shape.Centre;
            Shape.Refit(Parts);
            // A tyre's full swept fitting box is for construction. Do not ram curbs with it.
            Hull.Refit(Parts.FindAll(p => !GarageDesigns.IsWheel(p.Type) && p.Type != GarageDesigns.Pad));
            Body.Velocity += Vector3.Cross(Body.AngularVelocity,Body.Rotation*(Shape.Centre-previous));
            Motion.Refit(Parts,Shape);
            Revision++;
            Wake();
        }

        internal void Pose(float blend,float dt)
        {
            Root.SetPositionAndRotation(Body.RenderPosition(blend),Body.RenderRotation(blend));
            view.Pose(Motion,blend,Cockpit);
        }

        internal Fitting At(int3 cell)
        {
            foreach (var part in Parts) if (part.Contains(cell)) return part;
            return null;
        }

        internal Fitting At(Vector3 point) => At((int3)math.floor((float3)Body.Local(point)/VoxelShape.Cell));

        public void Dispose()
        {
            Shape.Dispose();
            Hull.Dispose();
            if (Root) UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}

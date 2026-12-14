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
        readonly List<Fitting> original, repairPlan;
        internal IReadOnlyList<Fitting> FactoryParts => original;
        internal IReadOnlyList<Fitting> RepairParts => repairPlan;
        internal int RepairRadius => Extent(repairPlan);
        internal void PreviewRepair(VoxelShape shape) => shape.Refit(repairPlan);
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
            // This instance owns the edits for one playground session. Neither
            // live damage nor restoring a rig mutates the library's templates.
            repairPlan = new List<Fitting>(plan);
            if (art != null)
            {
                Root = new GameObject(Name).transform;
                view = new GarageView(design,Root,art);
            }
            Restore();
            Place(Switchyard.Pitch(design));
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
            foreach (var part in repairPlan) Add(part.Fresh());
            Refit();
        }

        internal void Wake() => Quiet = 0;

        void Add(Fitting part)
        {
            part.Id = ++nextId;
            Parts.Add(part);
            if (art == null) return;
            bool split=part.Type is GarageDesigns.Tempest or GarageDesigns.Echo;
            var key=view.Model(part);
            var model = art.Show(split ? key+"Base" : key, Root, part.Center, part.Paint);
            if (split) art.Show(key+"Head",model,Vector3.zero,part.Paint);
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

        static int Extent(List<Fitting> parts)
        {
            int radius=0;
            foreach (var part in parts)
                radius = Mathf.Max(radius,Mathf.CeilToInt(part.Center.magnitude + .125f*math.length((float3)part.Size)));
            return radius;
        }

        void Refit()
        {
            Radius=Extent(Parts);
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

using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. A garage and a vehicle differ only in their plan, transform and moving fittings.</summary>
    internal sealed class MotorPool : IDisposable
    {
        internal readonly VoxelShape Shape = new VoxelShape();
        internal readonly List<Fitting> Parts = new List<Fitting>();
        internal readonly Transform Root;
        readonly Dictionary<Fitting,Transform> models = new Dictionary<Fitting,Transform>();
        readonly ModelLibrary art;
        readonly bool fixedSite;
        internal int Wheels, Jets;
        internal int Radius;

        internal MotorPool(ModelLibrary library, bool site)
        {
            art = library;
            fixedSite = site;
            Root = new GameObject(site ? "Belfry" : "Keel").transform;
            if (site) Root.position = new Vector3(0,-.22f,-14);
            Restore();
        }

        internal void Restore()
        {
            foreach (var model in models.Values) UnityEngine.Object.Destroy(model.gameObject);
            Parts.Clear();
            models.Clear();
            foreach (var part in fixedSite ? art.Workshop : art.Keel)
                Add(new Fitting(part.Type,part.Min,part.Size) { Paint = part.Paint, Turn = part.Turn });
            Refit();
        }

        void Add(Fitting part)
        {
            var model = art.Show((fixedSite ? "far" : "") + part.Type, Root, part.Center, part.Paint);
            if (part.Type == 6 && part.Center.x < 0) model.localScale = new Vector3(-1,1,1);
            else model.localRotation = Quaternion.Euler(0,part.Turn*90,0);
            models.Add(part,model);
            Parts.Add(part);
        }

        void Refit()
        {
            Wheels = Jets = Radius = 0;
            foreach (var part in Parts)
            {
                if (part.Type == 6) Wheels++;
                if (part.Type == 8) Jets++;
                Radius = Mathf.Max(Radius,Mathf.CeilToInt(part.Center.magnitude + .125f*math.length((float3)part.Size)));
            }
            Shape.Refit(Parts);
        }

        internal void Pose(DriveSimulation sim)
        {
            Root.SetPositionAndRotation(sim.Car.Position,sim.Car.Rotation);
            foreach (var part in Parts)
            {
                if (part.Type != 6) continue;
                var wheel = models[part];
                var c = part.Center;
                int i = (c.x>0 ? 2 : 0)+(c.z>0 ? 0 : 1);
                wheel.localPosition = c + Vector3.up*sim.WheelTravel[i];
                wheel.localRotation = Quaternion.Euler(sim.WheelSpin, c.z>0 ? sim.Steer*25 : 0,0);
            }
        }

        internal Fitting At(int3 cell)
        {
            foreach (var part in Parts) if (part.Contains(cell)) return part;
            return null;
        }

        internal bool Edit(int3 cell, int type)
        {
            if (math.any(math.abs(cell) > (fixedSite ? 48 : 18)) || cell.y < 0) return false;
            var prior = At(cell);
            if (type < 0)
            {
                if (prior == null || !prior.Structural) return false;
                Remove(prior);
            }
            else
            {
                if (prior != null || Parts.Count > (fixedSite ? 700 : 210)) return false;
                Add(new Fitting(type,cell,new int3(1)));
            }
            Refit();
            return true;
        }

        void Remove(Fitting part)
        {
            UnityEngine.Object.Destroy(models[part].gameObject);
            models.Remove(part);
            Parts.Remove(part);
        }

        internal bool Strike(Vector3 normal, float speed)
        {
            var point = -Root.InverseTransformDirection(normal)*4 + Vector3.up;
            float closest = float.MaxValue;
            Fitting hit = null;
            foreach (var part in Parts)
            {
                if (!part.Structural) continue;
                float d = (part.Center-point).sqrMagnitude;
                if (d < closest) { closest = d; hit = part; }
            }
            if (hit == null) return false;
            hit.Health -= Mathf.RoundToInt(speed*2.6f);
            if (hit.Health > 0) return false;
            Remove(hit);
            Refit();
            return true;
        }

        public void Dispose() => Shape.Dispose();
    }
}

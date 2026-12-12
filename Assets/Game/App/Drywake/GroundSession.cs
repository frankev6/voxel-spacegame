using Game.Core.Components;
using Game.Core.Net;
using Game.Data.Combat;
using Game.Voxel.Damage;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

namespace Game.App.Drywake
{
    // Private fixed world. Only the gameplay systems needed on the ground are installed.
    internal sealed class GroundSession : System.IDisposable
    {
        readonly World world = new World("Drywake");
        readonly Entity clock;
        readonly SystemHandle apply;
        readonly DamageStreams channels;
        EntityManager Entities => world.EntityManager;
        uint sequence;

        internal GroundSession()
        {
            var em = Entities;
            em.CreateSingleton(new SimRole { Value = SimRoleKind.Solo });
            clock = em.CreateEntity(typeof(SimClock), typeof(GameplayActive));
            world.GetOrCreateSystem<DamageStreamsSystem>();
            apply = world.GetOrCreateSystem<ImpulseApplySystem>();
            using var query = em.CreateEntityQuery(typeof(DamageStreams));
            channels = query.GetSingleton<DamageStreams>();
        }

        internal void Begin(uint tick)
        {
            Entities.SetComponentData(clock,new SimClock { Tick=tick, UniversalTime=tick/60.0 });
            channels.Impulses.BeginTick(tick);
            sequence = 0;
        }

        internal void Register(MotorPool ride)
        {
            ride.Entity = Entities.CreateEntity(typeof(PersistentId),typeof(LocalTransform),
                typeof(PhysicsVelocity), typeof(PhysicsMass));
            Entities.SetComponentData(ride.Entity,ride.Id);
        }

        internal void Push(MotorPool ride, Vector3 impulse, Vector3 point)
        {
            channels.Impulses.PostFromMainThread(new ImpulseRequest {
                Body = ride.Entity, Producer = ProducerKind.Impact, Sequence = sequence++,
                WorldPoint = point, WorldImpulse = impulse });
            ride.Wake();
        }

        internal void Commit(MotorPool[] rides)
        {
            var em = Entities;
            foreach (var ride in rides)
            {
                var body = ride.Body;
                var shape = ride.Shape;
                em.SetComponentData(ride.Entity,LocalTransform.FromPositionRotation(body.Position,body.Rotation));
                em.SetComponentData(ride.Entity,shape.DynamicMass);
                em.SetComponentData(ride.Entity,new PhysicsVelocity { Linear = body.Velocity,
                    Angular = Quaternion.Inverse(body.Rotation * shape.InertiaOrientation)*body.AngularVelocity });
            }
            if (sequence == 0) return;
            apply.Update(world.Unmanaged);
            foreach (var ride in rides)
            {
                var result = em.GetComponentData<PhysicsVelocity>(ride.Entity);
                ride.Body.Velocity = result.Linear;
                ride.Body.AngularVelocity = ride.Body.Rotation*ride.Shape.InertiaOrientation*(Vector3)result.Angular;
            }
        }

        public void Dispose() => world.Dispose();
    }
}

using System.Collections.Generic;
using Game.Core.Components;
using Game.Data.Definitions;
using Game.Data.Services;
using Game.Voxel.Damage;
using Game.Voxel.Grid;
using Game.Voxel.Model;
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.EditMode.Voxel.Damage
{
    public unsafe sealed class IntegrityReviewTests
    {
        static DamageStreamsData* Run(World world, SystemHandle system)
        {
            system.Update(world.Unmanaged); world.EntityManager.CompleteAllTrackedJobs();
            using var query = world.EntityManager.CreateEntityQuery(typeof(DamageStreams));
            var data = query.GetSingleton<DamageStreams>().Data; data->IntegrityHandle.Complete(); return data;
        }
        [Test] public void FormerSizeCap_DoesNotBlockHybridTraversal()
        {
            using var f = new TestGridFactory();
            var source = f.Bridge(); source.SetCell(0, default); var root = f.Spawn(source);
            f.World.CreateSystem<DamageStreamsSystem>();
            using var configQuery = f.EM.CreateEntityQuery(typeof(DamageConfig));
            var config = DamageConfig.Default; config.MaxFullFloodCells = 1; configQuery.SetSingleton(config);
            f.EM.GetBuffer<IntegritySeed>(root).Add(new IntegritySeed { Cell = new int3(-1,0,0) });
            f.EM.GetBuffer<IntegritySeed>(root).Add(new IntegritySeed { Cell = new int3(1,0,0) });
            var data = Run(f.World, f.World.CreateSystem<IntegritySystem>());
            Assert.AreEqual(0, data->Current.IntegritySizeDeferred);
            Assert.AreEqual(1, data->Islands.Length); Assert.AreEqual(27, data->Islands[0].CellCount);
            Assert.AreEqual(0, f.EM.GetBuffer<IntegritySeed>(root).Length);
        }
    }
}

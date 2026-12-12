using System.Collections.Generic;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    public sealed class DrywakeRockTests
    {
        [Test]
        public void CrossingABrickBoundaryRemovesVisibleSolidAndPhysicalContact()
        {
            using var cliff = new Badlands();
            using var body = new VoxelShape();
            body.Refit(new List<Fitting> { new Fitting(1,new int3(-1,0,-1),new int3(2,2,2)) });
            for (int x = -8; x < 8; x++)
            for (int z = 0; z < 3; z++) cliff.Column(x,z,0,6);
            Vector3 p = new Vector3(0,1,-.1f);
            Vector3 normal = default;
            float depth = 0;
            Assert.That(cliff.Contact(p, Quaternion.identity,body.Blob,1,ref normal,ref depth));
            Assert.That(normal.z, Is.LessThan(-.9f));
            Assert.That(depth, Is.GreaterThan(.08f));
            Assert.That(cliff.Cut(new Vector3(0,1,.5f),1.8f),Is.GreaterThan(0));
            depth = 0;
            Assert.That(cliff.Solid(new Vector3(-.2f,1,.1f)),Is.False);
            Assert.That(cliff.Contact(p, Quaternion.identity,body.Blob,1,ref normal,ref depth),Is.False);
            Assert.That(cliff.Contact(p+Vector3.right*3,Quaternion.identity,body.Blob,1,ref normal,ref depth));
            Assert.That(cliff.Cut(new Vector3(0,1,.5f),1.8f),Is.Zero);
        }

        [Test]
        public void VaultMustConnectToBedrockAndLosesItsTipWhenSevered()
        {
            using var cliff = new Badlands();
            var beds = new RockBeds();
            beds.Add(0,0,-2,4);
            beds.Add(0,0,4,6);
            beds.Add(1,0,5,6);
            beds.Add(2,0,6,7); // Only corner contact.
            beds.Bake(cliff);
            Assert.That(cliff.Solid(new Vector3(1.25f,3.25f,.25f)), Is.False);
            var tip = new Vector3(.75f,2.75f,.25f);
            Assert.That(cliff.Solid(tip));
            Assert.That(cliff.Cut(new Vector3(.25f,2.25f,.25f),.3f), Is.EqualTo(3));
            Assert.That(cliff.Solid(tip),Is.False);
            Assert.That(cliff.Solid(new Vector3(.25f,1.75f,.25f)));
        }

        [Test]
        public void FrameSavesMassAndLosesHealthAtSameOccupancy()
        {
            using var car = new VoxelShape();
            var slab = new Fitting(2, new int3(-1,0,-1), new int3(3,1,2));
            var frame = new Fitting(11,slab.Min,slab.Size);
            car.Refit(new List<Fitting> { slab });
            var center = car.Centre;
            Assert.That(car.Mass, Is.EqualTo(16.32f).Within(.001f));
            car.Refit(new List<Fitting> { frame });
            Assert.That(car.Mass, Is.EqualTo(6.12f).Within(.001f));
            Assert.That(car.Centre, Is.EqualTo(center));
            Assert.That(frame.Health,Is.LessThan(slab.Health));
        }

        [Test]
        public void SandCutChangesTheRoadAtTileSeams()
        {
            using var sand = new Sand();
            Vector3 point = new Vector3(-64,0,64);
            var before = sand.Height(-64,64);
            sand.Cut(point);
            Assert.That(sand.Height(-64,64), Is.LessThan(before-1));
            Assert.That(sand.Height(-64.001f,64),Is.EqualTo(sand.Height(-63.999f,64)).Within(.015f));
        }
    }
}

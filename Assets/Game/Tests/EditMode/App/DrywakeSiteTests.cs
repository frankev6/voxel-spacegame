using System.Collections.Generic;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    public sealed class DrywakeSiteTests
    {
        [Test]
        public void CopperFootingAndStoneAcrossNegativeBrickBoundary()
        {
            using var rocks=new Badlands();
            var stone=new Dictionary<int3,byte>();
            var metal=new Dictionary<int3,byte>();
            for(int x=-18;x<=-15;x++) stone[new int3(x,0,0)]=0;
            for(int x=-33;x<=-32;x++) metal[new int3(x,2,0)]=Switchyard.Copper;
            Assert.That(rocks.StampTrial(stone,metal),Is.Zero);
            var left=new Vector3(-8.25f,.25f,.25f);
            var right=new Vector3(-7.75f,.25f,.25f);
            var tip=new Vector3(-8.125f,.625f,.125f);
            Assert.That(rocks.CellSize(left),Is.EqualTo(.5f));
            Assert.That(rocks.CellSize(tip),Is.EqualTo(.25f));
            Assert.That(rocks.Cut(left,.1f),Is.EqualTo(1));
            Assert.That(rocks.Solid(tip));
            Assert.That(rocks.Cut(right,.1f),Is.EqualTo(3));
            Assert.That(rocks.TrialTint(false,tip),Is.Null);
            Assert.That(rocks.Cut(right,.1f),Is.Zero);
            Assert.That(rocks.Solid(left-Vector3.right*.5f));
            Assert.That(rocks.StampTrial(stone,metal),Is.Zero);
            Assert.That(rocks.TrialTint(false,tip),Is.EqualTo(Switchyard.Copper));
        }
    }
}

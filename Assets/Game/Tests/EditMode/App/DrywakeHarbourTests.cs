using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeHarbourTests
    {
        [Test]
        public void Spillway_ThroughAllFourPorts_HasClearWheelLinesAndNoCliffSteps()
        {
            using var terrain=new Badlands();
            terrain.Populate();
            for (int lateral=-2;lateral<=2;lateral+=2)
            {
                float previous=-2.75f;
                const float bend=30*PI*.75f;
                for (int step=0;step<=556;step++)
                {
                    float d=step*.5f;
                    float a=PI*.25f+Clamp((d-157)/30,0,PI*.75f);
                    float offset=Max(0,157-d)*.70710678f;
                    float x=-495+(30+lateral)*Cos(a)+offset;
                    float z=371-(30+lateral)*Sin(a)+offset+Max(0,d-157-bend);
                    Wheel(x,z,ref previous);
                }
                for (int k=0;k<=720;k++)
                {
                    float a=k*PI/360;
                    Wheel(-525+(54+lateral)*Sin(a),475-(54+lateral)*Cos(a),ref previous);
                    if (k%240==0) Assert.That(previous,Is.EqualTo(61-k/12).Within(.25f));
                }
            }

            void Wheel(float x,float z,ref float y)
            {
                var top=new Vector3(x,y+4,z);
                if (!terrain.Sample(top,5,out var hit) || terrain.Solid(top) || Abs(y-hit.Point.y)>.26f)
                    Assert.Fail($"Blocked spillway or missing wheel support at {x},{y},{z}.");
                y=hit.Point.y;
            }
        }

        [Test]
        public void SaltPlugs_CutFromTheTwoApproaches_LeaveTheOrchardAndLeakIntact()
        {
            using var terrain=new Badlands();
            terrain.Populate();
            var seal=HighWaterMark.Seal;
            var exit=HighWaterMark.Exit;
            Assert.That(terrain.Solid(seal));
            Assert.That(terrain.Solid(exit));
            Assert.That(terrain.Cut(seal+Vector3.right*.75f,2.35f),Is.GreaterThan(0));
            Assert.That(terrain.Solid(seal),Is.False);
            Assert.That(terrain.Solid(exit));
            Assert.That(terrain.Cut(exit-Vector3.right*.5f,2.35f),Is.GreaterThan(0));
            foreach (var point in new[]{seal,exit})
                for (float dy=-1;dy<=.5f;dy+=.25f)
                    for (float dx=-1;dx<=1;dx+=.25f)
                        Assert.That(terrain.Solid(point+new Vector3(dx,dy,0)),Is.False);
            for (int x=-595;x>=-628;x--)
            {
                Assert.That(terrain.Sample(new Vector3(x,3,481),3,out var ground));
                Assert.That(ground.Point.y,Is.EqualTo(1));
                Assert.That(ground.Surface,Is.EqualTo(GroundSurface.Metal));
            }
            for (float x=-587;x>=-593;x-=.25f)
            {
                Assert.That(terrain.Sample(new Vector3(x,3,481),3,out var sill));
                Assert.That(sill.Point.y,Is.InRange(.75f,1f),$"Walk through the cut at {x}");
            }
            Assert.That(terrain.Solid(HighWaterMark.Leak));
            Assert.That(Sand.Surface(HighWaterMark.Leak.x,HighWaterMark.Leak.z),Is.EqualTo(GroundSurface.Brine));
            Assert.That(terrain.Cut(HighWaterMark.Leak,.5f),Is.GreaterThan(0));
            Assert.That(terrain.Solid(HighWaterMark.Leak),Is.False);
        }
    }
}

#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.PlayMode.App
{
    // Signed boxes are already in rig coordinates. Compare with the stock installation
    // before touching the renderer. No new IDs or rules enter the workshop.
    [Serializable]
    internal sealed class TrialFit
    {
        public string id="",node="",mount="";
        public int profile=0,turn=0;
        public int[] min=null,cells=null;
        public float[] axle=null,travel=null;

        static int3 Grid(int[] c) => new int3(c[0],c[1],c[2]);
        static Vector3 Direction(float[] v) => new Vector3(v[0],v[1],v[2]);

        internal Fitting Match(MotorPool ride,Transform study)
        {
            var slot=ride.Parts.Single(p=>p.Type==profile && p.Turn==turn && p.Min.Equals(Grid(min)));
            Assert.That(slot.Size,Is.EqualTo(Grid(cells)),id);
            Assert.That(slot.Size,Is.EqualTo(GarageDesigns.Size(profile,turn)),id);
            var part=study.Find(node);
            Assert.That(part,Is.Not.Null,id);
            Assert.That(part.GetComponent<MeshFilter>(),Is.Not.Null,id);
            Assert.That(Vector3.Distance(part.localPosition,slot.Center),Is.LessThan(.0001f),id);
            var expected=GarageDesigns.Orientation(slot);
            Assert.That(Quaternion.Angle(part.localRotation,expected),Is.LessThan(.1f),id);
            var anchor=part.Find(mount);
            Assert.That(anchor,Is.Not.Null,id);
            Assert.That(anchor.localPosition.magnitude,Is.LessThan(.0001f),id);
            if (GarageDesigns.IsWheel(profile))
            {
                var m=ride.Motion.Contacts.Single(c=>c.Part==slot).Mount;
                Assert.That(m.Hub,Is.EqualTo(slot.Center));
                Assert.That(Vector3.Dot(expected*Direction(travel),m.Axis),Is.EqualTo(1).Within(.0001f));
                Assert.That(Vector3.Dot(expected*Direction(axle),Vector3.Cross(m.Axis,m.Forward)),Is.EqualTo(1).Within(.0001f));
            }
            return slot;
        }

        [Serializable]
        sealed class Snapshot
        {
            public int profile,turn;
            public int[] min,cells;
            public float[] hub;
            public float droop,bump,steer,radius,width,mass;
            public uint revision;
            public string stockSha256,workshop;
        }

        internal void SnapshotAt(string path,WheelContact wheel,float lockAngle,uint revision,string hash)
        {
            var m=wheel.Mount;
            Assert.That(lockAngle,Is.Positive);
            var data=new Snapshot {
                profile=profile,turn=turn,min=min,cells=cells,revision=revision,stockSha256=hash,
                hub=new[]{m.Hub.x,m.Hub.y,m.Hub.z},droop=m.Droop,bump=m.Bump,steer=lockAngle,
                radius=m.Radius,width=m.Width,mass=GarageDesigns.Mass(profile),
                workshop="Stock mount accepted. Intrusion refused (Wheel travel)."
            };
            File.WriteAllText(path,JsonUtility.ToJson(data,true));
        }

        internal static void VerifyReservations(MotorPool car)
        {
            var revision=car.Revision;
            var intruder=new Fitting(0,new int3(4,6,7),new int3(1));
            Assert.That(car.Check(intruder),Is.EqualTo("Wheel travel"));
            Assert.That(car.Change(revision,null,intruder,null),Is.False);
            Assert.That(car.Check(new Fitting(9,new int3(40),new int3(1))),Is.EqualTo("Needs support"));
            Assert.That(car.Revision,Is.EqualTo(revision));
            // Reverse insertion order in a deliberately small, independent plan.
            var stock=car.At(new int3(4,0,4));
            var carrier=new Fitting(9,new int3(3,6,7),new int3(1));
            using var reverse=new MotorPool(GarageDesigns.Keel,new(){carrier,intruder});
            Assert.That(reverse.Check(stock.Fresh()),Is.EqualTo("Wheel travel"));
            Assert.That(MotorPool.Touching(intruder,new Fitting(0,new int3(5,7,8),new int3(1)),out _),Is.False);
        }
    }
}
#endif

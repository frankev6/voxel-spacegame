using System.Collections.Generic;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 WLD-003. Inspect the native bake, including its signed Blender-to-Unity transform.</summary>
    [Category("Drywake")]
    public sealed class DrywakeFittingTests
    {
        internal static List<Fitting>[] ReadDesigns()
        {
            var art = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/App/Drywake/Art.bytes");
            Assert.That(art, Is.Not.Null, "The native Drywake bake is missing.");
            return ModelLibrary.ReadDesigns(art);
        }

        [Test]
        public void Plans_AllPitches_HaveIndependentSupportsAndWorkingSeats()
        {
            var plans = ReadDesigns();
            var counts = new[] { 4, 4, 6, 6, 4, 3, 2, 2, 4, 8, 4 };
            var seats = new[] { 2, 1, 2, 2, 1, 1, 1, 1, 2, 2, 1 };
            Assert.That(plans.Length, Is.EqualTo(counts.Length));
            var mounts = new List<SupportMount>();
            var ids = new HashSet<string>();
            for (int i = 0; i < plans.Length; i++)
            {
                string name = GarageDesigns.Name(i);
                Assert.That(ids.Add(GarageDesigns.ContentId(i)), Is.True);
                GarageDesigns.ReadSupports(i, plans[i], mounts);
                Assert.That(mounts.Count, Is.EqualTo(counts[i]), name);
                Assert.That(mounts.TrueForAll(m => m.Hover == (i == GarageDesigns.Undertow)), Is.True, name);
                Assert.That(mounts.Exists(m => m.Steering > 0f), Is.True, name);
                Assert.That(mounts.Exists(m => m.Powered), Is.True, name);
                Assert.That(plans[i].Exists(p => p.Type < 6), Is.True, name);
                Assert.That(plans[i].Exists(p => p.Type >= 9 && p.Type <= 14), Is.True, name);
                var chairs = plans[i].FindAll(p => GarageDesigns.IsSeat(p.Type));
                Assert.That(chairs.Count, Is.EqualTo(seats[i]), name);
                Assert.That(chairs.FindAll(GarageDesigns.Driver).Count, Is.EqualTo(1), name);
                foreach (var chair in chairs)
                    Assert.That((GarageDesigns.Controls(chair) - GarageDesigns.Seat(chair)).z, Is.Positive, name);
            }
        }

        [Test]
        public void JumpJets_KeepTheBakedKiteMountsAndThrustUp()
        {
            var mounts = ReadDesigns()[GarageDesigns.Kite].FindAll(part => part.Type == 17);
            Assert.That(GarageDesigns.JumpJet, Is.EqualTo(17));
            Assert.That(mounts.Count, Is.EqualTo(2));
            Assert.That(PilotHud.Types, Does.Contain(GarageDesigns.JumpJet));
            foreach (var part in mounts)
            {
                Assert.That(part.Size, Is.EqualTo(new int3(3, 4, 3)));
                Assert.That(GarageDesigns.ThrustAxis(part), Is.EqualTo(Vector3.up));
                Assert.That(GarageView.Model(GarageDesigns.Kite, part), Is.EqualTo("17"));
            }
        }

        [Test]
        public void Footprints_TurnedAndSigned_MatchOccupiedCellsWithoutOverlap()
        {
            var plans = ReadDesigns();
            var occupied = new HashSet<int3>();
            foreach (var plan in plans)
            {
                occupied.Clear();
                foreach (var part in plan)
                {
                    Assert.That(part.Size, Is.EqualTo(GarageDesigns.Size(part.Type, part.Turn)));
                    for (int x = 0; x < part.Size.x; x++)
                    for (int y = 0; y < part.Size.y; y++)
                    for (int z = 0; z < part.Size.z; z++)
                        if (!occupied.Add(part.Min + new int3(x, y, z)))
                            Assert.Fail($"Overlap at {part.Min} in the native plan.");
                }
            }
            var guard = plans[0].Find(p => p.Type == 2 && p.Turn == 1 && p.Min.x == 4);
            Assert.That(guard.Min, Is.EqualTo(new int3(4, 7, 7)));
            Assert.That(guard.Size, Is.EqualTo(new int3(2, 1, 3)));
            var jet = new Fitting(8, new int3(-4, 2, -4), GarageDesigns.Size(8, 3)) { Turn = 3 };
            Assert.That(Vector3.Dot(GarageDesigns.ThrustAxis(jet), Vector3.left), Is.GreaterThan(.999f));
            Assert.That(GarageDesigns.Nozzle(jet).x, Is.GreaterThan(jet.Center.x));
        }

        [Test]
        public void Supports_RemoveOneCorner_RetainOtherMountsAndSteeringSigns()
        {
            var plans = ReadDesigns();
            var before = new List<SupportMount>();
            var after = new List<SupportMount>();
            for (int i = 0; i < plans.Length; i++)
            {
                GarageDesigns.ReadSupports(i, plans[i], before);
                foreach (var removed in before)
                {
                    removed.Part.Health = 0;
                    GarageDesigns.ReadSupports(i, plans[i], after);
                    Assert.That(after.Count, Is.EqualTo(before.Count - 1));
                    foreach (var retained in after)
                    {
                        Assert.That(retained.Part, Is.Not.SameAs(removed.Part));
                        var prior = before.Find(m => m.Part == retained.Part);
                        Assert.That(retained.Hub, Is.EqualTo(prior.Hub));
                        Assert.That(retained.Steering, Is.EqualTo(prior.Steering));
                    }
                    removed.Part.Health = removed.Part.Strength;
                }
            }
        }
    }
}

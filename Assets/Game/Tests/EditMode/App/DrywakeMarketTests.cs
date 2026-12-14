using Game.App.Drywake;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeMarketTests
    {
        [Test]
        public void Market_AllEightCounters_ReachableOnFootAtDiverScale()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/App/Drywake/Market.dwmodel");
            Assert.That(model.transform.childCount,Is.EqualTo(8));
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var home=sim.Diver.Position;
            for(int i=1;i<=8;i++)
            {
                var stop=MarketWalk.Stop(i);
                var shop=model.transform.GetChild(i-1);
                Assert.That(shop.name,Is.EqualTo(stop.Name.Replace("The ","").Replace(" ","").ToLowerInvariant()));
                Assert.That(shop.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.GreaterThan(100));
                Assert.That(sim.VisitMarket(i) && sim.OnFoot && sim.DiverGrounded,Is.True,stop.Name);
                for (int tick=0;tick<stop.Distance*8;tick++)
                {
                    valley.Step(new DriveInput{Throttle=1,Yaw=stop.Yaw});
                    if (sim.OnStreet || Mathf.Abs(sim.Diver.Position.x-stop.Origin.x)>.25f)
                        Assert.Fail(stop.Name+" drifted on tick "+tick+" at "+sim.Diver.Position);
                }
                for (int tick=0;tick<35;tick++) valley.Step(new DriveInput{Yaw=stop.Yaw});
                Vector3 delta=sim.Diver.Position-stop.Origin;
                Assert.That(sim.DiverGrounded,Is.True,stop.Name+" "+delta);
                Assert.That(Mathf.Abs(delta.z),Is.InRange(3f,8f),stop.Name+" "+delta);
                Assert.That(Mathf.Abs(delta.y),Is.LessThan(i==8?3f:.4f),stop.Name+" "+delta);
                sim.ReturnHome();
                Assert.That(sim.Diver.Position,Is.EqualTo(home));
            }
        }
    }
}

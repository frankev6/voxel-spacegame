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
        public void Molter_EntranceLightsBeforeTheGreeting_AndDimsAfterReturningHome()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/App/Drywake/Market.dwmodel");
            var shop=Object.Instantiate(model.transform.Find("molter"));
            try
            {
                var rig=new MolterRig(shop);
                var props=new MaterialPropertyBlock();
                var roof=shop.GetComponent<MeshRenderer>();
                Vector4 Visitor(float x,float y,float z)
                {
                    rig.UpdatePose(new Vector3(x,y,z),DriveSimulation.TickDelta);
                    roof.GetPropertyBlock(props);
                    return props.GetVector("_CaveVisitor");
                }
                Assert.That(Visitor(0,1.6f,81),Is.EqualTo(new Vector4(0,1.6f,81,2)));
                Assert.That(props.GetFloat("_ShellWave"),Is.Zero);
                Assert.That(Visitor(-1,2,33).z,Is.EqualTo(33));
                Assert.That(Visitor(0,29,69).w,Is.EqualTo(1),"Above the mouth");
                Assert.That(Visitor(0,2,81).w,Is.EqualTo(2));
                Assert.That(Visitor(0,2,365).w,Is.EqualTo(1),"After a jump home");
                shop.Find("mantle/face").GetComponent<MeshRenderer>().GetPropertyBlock(props);
                Assert.That(props.GetVector("_CaveVisitor"),Is.EqualTo(Vector4.zero));
            }
            finally { Object.DestroyImmediate(shop.gameObject); }
        }

        [Test]
        public void Molter_CaveBlocksTheSidesAndBack_LeavesTheMouthAndJetRouteOpen()
        {
            using var bank=new VoxelBank(null,null,4);
            var origin=MarketWalk.Stop(4).Origin;
            bool Solid(float x,float y,float z) => bank.Solid(origin+new Vector3(x,y,z));
            MarketWalk.BlockOut(bank,1);
            Assert.That(Solid(0,8,-19),Is.False,"Unrelated live previews must not load the cave");
            MarketWalk.BlockOut(bank,1<<3);
            Assert.That(Solid(0,8,-19),Is.True);
            Assert.That(Solid(0,8,-15),Is.False);
            Assert.That(Solid(1,6,-21),Is.True,"Rear rock terraces");
            Assert.That(Solid(1,6,-43),Is.False,"Clear beyond the terraces");
            foreach (int side in new[]{-1,1})
            {
                Assert.That(Solid(side*28,2,11),Is.True,"Inner chamber wall");
                Assert.That(Solid(side*16,2,11),Is.False,"The chamber widens");
                Assert.That(Solid(side*28,2,42),Is.False,"Leave the first four shells exposed");
            }
            for (float y=.5f;y<=19;y+=bank.Cell)
                Assert.That(Solid(-10,y,11.6f),Is.False,"Flight path beside the counter");
        }

        [Test]
        public void Molter_ApproachHasSkyUntilTheBrokenOverhang_AndSupportAboveTheCounter()
        {
            using var bank=new VoxelBank(null,null,4);
            MarketWalk.BlockOut(bank,1<<3);
            var origin=MarketWalk.Stop(4).Origin;
            for (float z=71;z>=21;z-=bank.Cell)
                Assert.That(bank.Top(origin+new Vector3(0,55,z),50,out _),Is.False,
                    "No second entrance over the free-standing arches");
            for (float z=12;z>=-12;z-=bank.Cell)
            {
                Assert.That(bank.Solid(origin+new Vector3(0,19,z)),Is.False,"Clear approach");
                Assert.That(bank.Top(origin+new Vector3(0,55,z),29,out float top),Is.True);
                Assert.That(top-origin.y,Is.InRange(30f,40f));
            }
            Assert.That(bank.Solid(origin+new Vector3(13,40,1)),Is.True,"High crag");
            Assert.That(bank.Solid(origin+new Vector3(-13,40,1)),Is.False,"Lower shoulder");
        }

        [Test]
        public void Molter_FollowsHelmetsAcrossAndAboveTheCounter_ThenReleasesBehind()
        {
            var stage=new GameObject("Market test");
            try
            {
                var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/App/Drywake/Market.dwmodel");
                var rig=MarketWalk.Place(model,stage.transform);
                var shop=stage.transform.GetChild(0).Find("molter");
                var face=shop.Find("mantle/face");
                var pupil=face.Find("eye0/pupil0");
                var start=pupil.localPosition;
                var visitor=shop.position+new Vector3(0,1.64f,14);
                void Move(Vector3 target,int ticks)
                {
                    for (int i=0;i<ticks;i++) rig.UpdatePose(target,DriveSimulation.TickDelta);
                }
                Move(visitor+Vector3.left*7,60);
                Assert.That(pupil.localPosition.x,Is.LessThan(start.x-.05f));
                Assert.That(face.forward.x,Is.LessThan(-.15f));
                float low=pupil.localPosition.y;
                Move(visitor+Vector3.right*7,6);
                Assert.That(pupil.localPosition.x,Is.GreaterThan(start.x),"Eyes should lead the head");
                Assert.That(face.forward.x,Is.LessThan(0));
                Move(visitor+Vector3.right*7+Vector3.up*13,60);
                Assert.That(face.forward.x,Is.GreaterThan(.15f));
                Assert.That(pupil.localPosition.y,Is.GreaterThan(low+.02f));
                Assert.That(Quaternion.Angle(face.localRotation,Quaternion.identity),Is.LessThan(34));
                Move(shop.position-Vector3.forward*10,60);
                Assert.That(pupil.localPosition,Is.EqualTo(start));
                Assert.That(Quaternion.Angle(face.localRotation,Quaternion.identity),Is.LessThan(.01f));
            }
            finally { Object.DestroyImmediate(stage); }
        }

        [Test]
        public void Molter_FansInPairs_ThenUnfurlsTheSeedWithoutMovingTheStall()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/App/Drywake/Market.dwmodel");
            var shop=Object.Instantiate(model.transform.Find("molter"));
            try
            {
                shop.localScale=Vector3.one*MarketWalk.Stop(4).Scale;
                var rig=new MolterRig(shop);
                var visitor=shop.position+new Vector3(0,1.62f,15);
                var fan=shop.Find("mantle/face/fan0");
                var edge=shop.Find("mantle/face/fan6");
                var shoulder=shop.Find("mantle/amberShoulder");
                var seed=shoulder.Find("offer/wrist/seed");
                var resting=shoulder.InverseTransformPoint(seed.position);
                var petal=seed.Find("petal2");
                var f=fan.localRotation;
                var e=edge.localRotation;
                var p=petal.localRotation;
                var at=seed.position;
                var surface=shop.GetComponent<MeshRenderer>();
                var bounds=surface.bounds;
                var properties=new MaterialPropertyBlock();
                void Advance(int ticks)
                {
                    for (int i=0;i<ticks;i++) rig.UpdatePose(visitor,DriveSimulation.TickDelta);
                }
                Advance(31);
                surface.GetPropertyBlock(properties);
                Assert.That(properties.GetFloat("_ShellWave"),Is.GreaterThan(0));
                Assert.That(Quaternion.Angle(fan.localRotation,f),Is.GreaterThan(15));
                Assert.That(Quaternion.Angle(edge.localRotation,e),Is.LessThan(10));
                Assert.That(Vector3.Distance(resting,shoulder.InverseTransformPoint(seed.position)),
                    Is.LessThan(.16f),"the arm should be within its resting swing");
                Advance(208);
                Assert.That(seed.position.y-at.y,Is.GreaterThan(1));
                Assert.That(seed.position.z-at.z,Is.GreaterThan(1));
                var crest=shop.Find("mantle/face/fan7").GetComponent<MeshRenderer>();
                Assert.That(seed.position.z,Is.GreaterThan(crest.bounds.max.z),
                    "The open seed should come forward of the crown for a visitor at centre");
                Assert.That(Quaternion.Angle(petal.localRotation,p),Is.GreaterThan(32));
                Assert.That(surface.bounds,Is.EqualTo(bounds));
                surface.GetPropertyBlock(properties);
                Assert.That(properties.GetVector("_OpenSeed").w,Is.GreaterThan(.75f));
                Advance(210);
                surface.GetPropertyBlock(properties);
                Assert.That(properties.GetVector("_OpenSeed").w,Is.EqualTo(0));
                Assert.That(Vector3.Distance(resting,shoulder.InverseTransformPoint(seed.position)),
                    Is.LessThan(.16f),"the arm should be within its resting swing");
                Assert.That(Quaternion.Angle(petal.localRotation,p),Is.LessThan(.1f));
            }
            finally { Object.DestroyImmediate(shop.gameObject); }
        }

        [Test]
        public void Molter_BreathesWithoutACustomer_AndKeepsBothEndsOfTheSiphonAttached()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/App/Drywake/Market.dwmodel");
            var shop=Object.Instantiate(model.transform.Find("molter"));
            try
            {
                shop.localScale=Vector3.one*MarketWalk.Stop(4).Scale;
                var rig=new MolterRig(shop);
                var body=shop.Find("mantle");
                var tap=body.Find("face/cord/tap");
                var ferrule=body.Find("blueShoulder/blueElbow/blueWrist/ferrule");
                var mask=body.Find("face");
                var cast=mask.localPosition;
                Transform[] parts={body,body.Find("rib2"),body.Find("gill3"),body.Find("amberShoulder"),
                    body.Find("blueShoulder/blueElbow"),ferrule.parent,body.Find("sorter/hand"),
                    mask.Find("feeler3"),mask.Find("lure0")};
                var initial=System.Array.ConvertAll(parts,p=>p.localRotation);
                var angles=new float[parts.Length];
                float worstGap=0;
                for (int i=0;i<810;i++)
                {
                    Vector3 target=i<210?new Vector3(0,1.6f,35):
                        new Vector3(11*Mathf.Sin(i*.027f),7+7*Mathf.Cos(i*.021f),11.5f);
                    rig.UpdatePose(target,DriveSimulation.TickDelta);
                    worstGap=Mathf.Max(worstGap,Vector3.Distance(tap.position,ferrule.position));
                    if (i<210)
                        for (int j=0;j<parts.Length;j++)
                            angles[j]=Mathf.Max(angles[j],Quaternion.Angle(initial[j],parts[j].localRotation));
                    if (Mathf.Abs(mask.forward.x)>.27f && mask.localPosition.z<cast.z+.15f)
                        Assert.Fail("The neck did not extend into the turn");
                }
                Assert.That(worstGap,Is.LessThan(.001f));
                for (int i=0;i<parts.Length;i++) Assert.That(angles[i],Is.GreaterThan(1f),parts[i].name);
                Assert.That(shop.position,Is.EqualTo(Vector3.zero));
            }
            finally { Object.DestroyImmediate(shop.gameObject); }
        }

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

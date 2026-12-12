using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakePreviewTests
    {
        ModelLibrary art;
        GameObject root;
        WorkshopGhost ghost;

        [OneTimeSetUp]
        public void ReadModels()
        {
            const string folder="Assets/Game/App/Drywake/";
            art=new ModelLibrary(AssetDatabase.LoadAssetAtPath<TextAsset>(folder+"Art.bytes"),
                AssetDatabase.LoadAssetAtPath<Material>(folder+"Ochre.mat"));
        }

        [SetUp]
        public void Open()
        {
            root=new GameObject("Preview fixture");
            ghost=new WorkshopGhost(art,root.transform);
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(root);

        [OneTimeTearDown]
        public void ReleaseModels() => art?.Dispose();

        [Test]
        public void EveryStockMesh_RetainsItsOwnSizeAndFollowsTheTurnOnATiltedRig()
        {
            using var car=new MotorPool(GarageDesigns.Spar,art.Plans[GarageDesigns.Spar]);
            var angle=Quaternion.Euler(-12,54,18);
            car.Place(new Pose(new Vector3(2,3,-8),angle));
            foreach (int type in PilotHud.Types)
            for (int turn=0;turn<4;turn++)
            {
                var part=new Fitting(type,new int3(2,4,0),GarageDesigns.Size(type,turn)){ Turn=turn };
                var at=new Placement { Found=true, Ride=car, Next=part, Issue="", Turn=angle,
                    Free=car.Body.Transform(part.Center), Size=(float3)part.Size*VoxelShape.Cell };
                ghost.Present(at);
                Assert.That(ghost.Model.GetComponent<MeshFilter>().sharedMesh.name,Is.EqualTo(type.ToString()));
                Assert.That(ghost.Model.localScale,Is.EqualTo(Vector3.one));
                Assert.That(ghost.Model.position,Is.EqualTo(at.Free));
                var expected=angle*Quaternion.Euler(0,turn*90,0);
                Assert.That(Quaternion.Angle(ghost.Model.rotation,expected),Is.LessThan(.1f));
            }
            Assert.That(root.transform.childCount,Is.EqualTo(1),"Changing tools must reuse the preview");
            ghost.Present(default);
            Assert.That(ghost.Model.gameObject.activeSelf,Is.False);
        }

        [TestCase(GarageDesigns.Ballast,GarageDesigns.Tempest)]
        [TestCase(GarageDesigns.Kite,GarageDesigns.Echo)]
        [TestCase(GarageDesigns.Splinter,GarageDesigns.Rift)]
        public void Specialist_MountFitsOutsideTheSeatAndCanBeRebuilt(int design,int type)
        {
            Assert.That(PilotHud.Types,Does.Contain(type));
            Assert.That(GarageDesigns.IsTurret(type));
            var plan=art.Plans[design];
            var mount=plan.Find(p=>p.Type==type);
            Assert.That(mount,Is.Not.Null);
            // Remove it from the template first. A factory socket would bypass
            // the rider volume and wheel clearance checks in the workshop.
            using var rig=new MotorPool(design,plan.FindAll(p=>p!=mount));
            var fitted=mount.Fresh();
            var initial=rig.Shape.Mass;
            Assert.That(rig.Check(fitted),Is.Empty);
            Assert.That(rig.Change(rig.Revision,null,fitted,null));
            Assert.That(rig.Shape.Mass-initial,Is.EqualTo(GarageDesigns.Mass(type)).Within(.02f));
            Assert.That(rig.Strike(rig.Body.Transform(fitted.Center),fitted.Strength,null));
            Assert.That(rig.At(fitted.Min),Is.Null);
            rig.Restore();
            Assert.That(rig.At(fitted.Min).Type,Is.EqualTo(type));
            Assert.That(rig.At(fitted.Min).Health,Is.EqualTo(fitted.Strength));
        }

        [TestCase(GarageDesigns.Tempest)]
        [TestCase(GarageDesigns.Echo)]
        public void Swivel_PreviewContainsBothSectionsAtTheirNeutralPose(int type)
        {
            var whole=art.Shape(type.ToString());
            var pedestal=art.Shape(type+"Base");
            var head=art.Shape(type+"Head");
            var bounds=pedestal.bounds;
            bounds.Encapsulate(head.bounds);
            Assert.That(Vector3.Distance(bounds.min,whole.bounds.min),Is.LessThan(.001f));
            Assert.That(Vector3.Distance(bounds.max,whole.bounds.max),Is.LessThan(.001f));
            Assert.That(whole.GetIndexCount(0),Is.EqualTo(pedestal.GetIndexCount(0)+head.GetIndexCount(0)));
        }

        [Test]
        public void SnappedWheel_UsesTheLostMountAndMirroredHubDespiteTheSelectedTurn()
        {
            using var valley=new Valley(art.Plans);
            var keel=valley.Rides[GarageDesigns.Keel];
            var wheel=keel.Parts.Find(p=>p.Type==GarageDesigns.Wheel && p.Center.x<0 && p.Center.z>0);
            var centre=keel.Body.Transform(wheel.Center);
            Assert.That(keel.Strike(centre,wheel.Strength+1,null));
            var eye=centre+Vector3.left*2.5f;
            valley.Sim.Diver.Position=new Vector3(eye.x,.02f,eye.z);
            var at=valley.Pick(new Ray(eye,Vector3.right),GarageDesigns.Wheel,1);
            Assert.That(at.Issue,Is.Empty);
            Assert.That(at.Next.Turn,Is.EqualTo(wheel.Turn));
            ghost.Present(at);
            Assert.That(ghost.Model.position,Is.EqualTo(centre));
            Assert.That(ghost.Model.localScale,Is.EqualTo(new Vector3(-1,1,1)));
            Assert.That(Quaternion.Angle(ghost.Model.rotation,Quaternion.identity),Is.LessThan(.1f));
            Assert.That(ghost.Model.GetComponent<MeshFilter>().sharedMesh.name,Is.EqualTo("6"));
            valley.Edit(at,1);
            Assert.That(keel.At(wheel.Min),Is.SameAs(at.Next));
        }

        [Test]
        public void KeelBodywork_UsesTheGuardMeshAndPreservesPaintUnderTheValidityTint()
        {
            using var car=new MotorPool(GarageDesigns.Keel,art.Plans[GarageDesigns.Keel]);
            car.Coat(2);
            var guard=car.Parts.Find(p=>p.Type==2 && p.Center.x==1.25f && p.Center.y==1.875f);
            var at=new Placement { Found=true, Ride=car, Next=guard, Free=guard.Center,
                Turn=Quaternion.identity,Issue="Occupied" };
            ghost.Present(at);
            var mesh=ghost.Model.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.name,Is.EqualTo("keelGuard"));
            var coat=new MaterialPropertyBlock();
            var renderer=ghost.Model.GetComponent<MeshRenderer>();
            renderer.GetPropertyBlock(coat);
            Assert.That(coat.GetFloat("_Swatch"),Is.EqualTo((float)guard.Paint));
            Assert.That(coat.GetFloat("_Recovered"),Is.EqualTo(2f));
            Assert.That(coat.GetFloat("_Placement"),Is.EqualTo(-1f));
            at.Issue="";
            ghost.Present(at);
            renderer.GetPropertyBlock(coat);
            Assert.That(coat.GetFloat("_Placement"),Is.EqualTo(1f));
            Assert.That(ghost.Model.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(mesh));
        }

        [TestCase(0,.25f)]
        [TestCase(9,.5f)]
        public void TerrainStock_UsesTheBankCellSize(int type,float cell)
        {
            ghost.Present(new Placement { Found=true,Next=new Fitting(type,new int3(0),new int3(1)),
                Free=Vector3.up,Turn=Quaternion.identity,Size=Vector3.one*cell,Issue="" });
            Assert.That(ghost.Model.localScale,Is.EqualTo(Vector3.one*(cell/VoxelShape.Cell)));
            Assert.That(ghost.Model.GetComponent<MeshFilter>().sharedMesh.name,Is.EqualTo(type.ToString()));
        }
    }
}

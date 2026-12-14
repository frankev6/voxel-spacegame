#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Game.Tests.PlayMode.App
{
    public sealed partial class DrywakeTrialTests
    {
        [Serializable]
        sealed class Stamp
        {
            public string key="",bank="";
            public int[] min=null,size=null;
            public int type=0;
        }

        [Serializable]
        sealed class Anchor { public string bank=""; public int[] cell=null; }

        [Serializable]
        sealed class Trim
        {
            public string node="";
            public Anchor[] anchors=null;
            public bool all=false;
        }

        [Serializable]
        sealed partial class Site
        {
            public int seed=0,version=0;
            public string modelSha256="";
            public int[] origin=null,left=null,right=null,pipe=null,deck=null,alternate=null;
            public Stamp[] boxes=null;
            public Trim[] details=null;
            internal Vector3 Origin => (Vector3)(float3)XYZ(origin);
            internal static int3 XYZ(int[] v) => new int3(v[0],v[1],v[2]);
            internal Vector3 Point(int[] cell,bool rock=false) =>
                Origin+(Vector3)(((float3)XYZ(cell)+.5f)*(rock?.5f:.25f));

            internal int Install(Badlands rocks,bool first)
            {
                var metal=new Dictionary<int3,byte>();
                var stone=new Dictionary<int3,byte>();
                Assert.That(version,Is.EqualTo(1));
                foreach(var box in boxes)
                {
                    Assert.That(box.bank,Is.EqualTo("stone").Or.EqualTo("works"));
                    var bank=box.bank=="stone"?stone:metal;
                    int scale=bank==stone?2:4;
                    var p=XYZ(box.min)+XYZ(origin)*scale;
                    var to=p+XYZ(box.size);
                    Assert.That(math.all(to>p) && p.y>=0 && to.y<=32*scale &&
                        p.x>=-72*scale && to.x<=72*scale && p.z>=-56*scale && to.z<=56*scale,
                        Is.True,box.key);
                    for(int x=p.x;x<to.x;x++)
                    for(int z=p.z;z<to.z;z++)
                    for(int y=p.y;y<to.y;y++)
                    {
                        var cell=new int3(x,y,z);
                        if(box.type<0) bank.Remove(cell);
                        else bank[cell]=checked((byte)box.type);
                    }
                }
                // Only the resolved cells enter the two real banks. Never overwrite the yard.
                if(first)
                {
                    foreach(var cell in metal.Keys)
                        if(rocks.Solid((float3)cell*.25f+.125f)) Assert.Fail("Occupied works "+cell);
                    foreach(var cell in stone.Keys)
                        if(rocks.Solid((float3)cell*.5f+.25f)) Assert.Fail("Occupied stone "+cell);
                }
                Assert.That(rocks.StampTrial(stone,metal),Is.Zero,"Floating site cells");
                foreach(var cell in metal)
                    if(rocks.TrialTint(false,(float3)cell.Key*.25f+.125f)!=cell.Value) Assert.Fail("Lost works "+cell.Key);
                foreach(var cell in stone)
                    if(rocks.TrialTint(true,(float3)cell.Key*.5f+.25f)!=cell.Value) Assert.Fail("Lost stone "+cell.Key);
                return metal.Count+stone.Count;
            }

            internal void Refresh(Transform root,Badlands rocks)
            {
                bool Present(Anchor a)
                {
                    bool rock=a.bank=="stone";
                    return rocks.TrialTint(rock,Point(a.cell,rock)).HasValue;
                }
                foreach(var d in details)
                {
                    var node=root.Find(d.node);
                    Assert.That(node,Is.Not.Null,d.node);
                    Assert.That(d.anchors,Is.Not.Empty);
                    node.gameObject.SetActive(d.all?d.anchors.All(Present):d.anchors.Any(Present));
                }
            }
        }

        [Serializable]
        sealed partial class SiteResult
        {
            public string modelSha256;
            public int seed,cells,lost,glints;
            public Vector3 leak;
            public float gain;
            public uint tick;
        }

        IEnumerator Crossing(Transform root,Site site)
        {
            // The boot camera and day cycle stay active. Never advance its Valley twice.
            var backdrop=player.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
            var parked=player.Simulation.Rides.Where(r=>r.Root.gameObject.activeSelf).ToArray();
            foreach(var renderer in backdrop) renderer.enabled=false;
            foreach(var rig in parked) rig.Root.gameObject.SetActive(false);
            var stage=new GameObject("Works trial").transform;
            root.position=site.Origin;
            using var art=new ModelLibrary(player.Art,player.Ochre);
            using var world=new Valley(art.Plans,art,stage,player.Ochre);
            using var spray=new ExpeditionView(stage,lens.transform,player.Ochre,player.Dust);
            var sound=new ExpeditionSound();
            var suit=new DiverView(world,art,stage);
            var rocks=world.Rocks;
            var sim=world.Sim;
            var datum=site.Origin;
            var leak=world.Journeys.Leak=site.Point(site.pipe);
            var deck=site.Point(site.deck);
            var proof=new SiteResult {modelSha256=site.modelSha256,seed=site.seed,leak=leak};
            void Verify(bool supported,bool flowing)
            {
                site.Refresh(root,rocks);
                Assert.That(rocks.Solid(deck),Is.EqualTo(supported),"deck");
                Assert.That(world.Free(deck),Is.EqualTo(!supported),"deck collision");
                Assert.That(world.Trace(deck+Vector3.up,Vector3.down,1.25f,out _,null,true),
                    Is.EqualTo(supported),"deck trace");
                Assert.That(rocks.Solid(site.Point(site.alternate)),Is.True,"ramp");
                Assert.That(root.Find("cable").gameObject.activeSelf,Is.EqualTo(supported));
                Assert.That(root.Find("copper").gameObject.activeSelf,Is.EqualTo(flowing));
                Assert.That(root.Find("detour").gameObject.activeSelf,Is.True);
                // Sample the splash and gain at the same audible phase.
                world.Journeys.Step(world);
                spray.Present(world,1);
                sound.Follow(world,sim.Diver.Position,false);
                Assert.That(spray.DripGlints>0,Is.EqualTo(flowing),"fresh drips");
                Assert.That(sound.DropGain>0,Is.EqualTo(flowing),"drop gain");
            }
            IEnumerator View(int index,Vector3 eye,Vector3 aim,float fov=48)
            {
                frame=index;
                lens.transform.position=datum+eye;
                lens.transform.LookAt(datum+aim);
                foreach(var rig in world.Rides) rig.Pose(1,0);
                suit.Present(false,false,.016f,0,90,1);
                spray.Present(world,1);
                yield return Capture(datum+eye,datum+aim,fov);
            }
            try
            {
                // Clear the old Mantle pitch from the northern approach.
                world.Rides[2].Place(new Pose(new Vector3(-67,2,-29),Quaternion.identity));
                foreach(var rig in world.Rides)
                    if(rig.Design!=GarageDesigns.Keel) rig.Root.gameObject.SetActive(false);
                proof.cells=site.Install(rocks,true);
                Assert.That(rocks.TrialTint(false,leak),Is.EqualTo(Switchyard.Copper));
                sim.Diver.Position=datum+new Vector3(-4.75f,.01f,-.25f);
                sim.Diver.Save();
                while(sim.Tick<43) world.Step(default);
                Verify(true,true);
                proof.tick=sim.Tick;
                proof.gain=sound.DropGain;
                proof.glints=spray.DripGlints;
                var eye=new Vector3(-10,6,-10);
                var aim=new Vector3(1,1,0);
                yield return View(0,eye,aim);
                yield return View(1,leak-datum+new Vector3(-4,-.42f,-2),leak-datum-Vector3.up*.78f,40);
                Assert.That(rocks.Edit(leak,-1),Is.True);
                Assert.That(rocks.Edit(leak,-1),Is.False,"repeat removal");
                Verify(true,false);
                var first=site.Point(site.left);
                Assert.That(rocks.Cut(first,.09f),Is.EqualTo(1));
                Assert.That(rocks.Cut(first,.09f),Is.Zero);
                Verify(true,false);
                yield return View(2,new Vector3(-5,1,-6),site.Point(site.left)-datum,40);
                proof.lost=rocks.Cut(site.Point(site.right),.09f);
                Assert.That(proof.lost,Is.GreaterThan(1),"span still connected");
                Verify(false,false);
                for(int i=0;i<40;i++) world.Step(default);
                yield return View(3,eye,aim);
                yield return View(4,new Vector3(-6,1.5f,-6),new Vector3(6,1,1));
                var plant=site.details.FirstOrDefault(d=>d.node=="stem_0");
                if(plant!=null)
                {
                    var rootCell=site.Point(plant.anchors.Single().cell,true);
                    Assert.That(root.Find(plant.node).gameObject.activeSelf);
                    Assert.That(rocks.CellSize(rootCell),Is.EqualTo(.5f));
                    Assert.That(rocks.Edit(rootCell,-1),Is.True);
                    site.Refresh(root,rocks);
                    Assert.That(root.Find(plant.node).gameObject.activeSelf,Is.False);
                    Assert.That(rocks.Solid(site.Point(site.alternate)),Is.True);
                }
                world.ResetTrialDebris();
                Assert.That(site.Install(rocks,false),Is.EqualTo(proof.cells));
                while(sim.Tick%60!=43) world.Step(default);
                Verify(true,true);
                yield return View(5,eye,aim);
                if(plant!=null) Assert.That(root.Find(plant.node).gameObject.activeSelf);
                yield return Traverse(world,site,proof,root,suit,spray);
                File.WriteAllText(Path.Combine(folder,"site-result.json"),JsonUtility.ToJson(proof,true));
            }
            finally
            {
                Object.Destroy(stage.gameObject);
                foreach(var rig in parked) rig.Root.gameObject.SetActive(true);
                foreach(var renderer in backdrop) renderer.enabled=true;
            }
        }
    }
}
#endif

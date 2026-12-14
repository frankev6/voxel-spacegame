#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Game.Tests.PlayMode.App
{
    public sealed partial class DrywakeTrialTests
    {
        // Record the real mixer with an idle AudioSource. Batch machines need no output device.
        sealed class Monitor
        {
            readonly int rate=Mathf.Max(8000,AudioSettings.outputSampleRate);
            readonly MemoryStream pcm=new();
            readonly float[] samples;

            internal Monitor() => samples=new float[rate/60];

            internal void Tick(MotorAudio audio)
            {
                audio.Mix(samples,1);
                foreach(float value in samples)
                {
                    if(!float.IsFinite(value)) Assert.Fail("Nonfinite audio");
                    short sample=(short)(Mathf.Clamp(value,-1,1)*32767);
                    pcm.WriteByte((byte)sample);
                    pcm.WriteByte((byte)(sample>>8));
                }
            }

            internal void Save(string path)
            {
                using var file=new BinaryWriter(File.Create(path));
                file.Write("RIFF".ToCharArray());
                file.Write(36+(int)pcm.Length);
                file.Write("WAVEfmt ".ToCharArray());
                file.Write(16);
                file.Write((short)1);
                file.Write((short)1);
                file.Write(rate);
                file.Write(rate*2);
                file.Write((short)2);
                file.Write((short)16);
                file.Write("data".ToCharArray());
                file.Write((int)pcm.Length);
                file.Write(pcm.ToArray());
            }
        }

        [Serializable]
        sealed class Emission
        {
            public float lift,dry,mixed,wet,afterCut,cold,mutedTail;
            public int bubbles,packBubbles;
            public uint original,repaired;
        }

        IEnumerator Outlets(Transform source,Study study)
        {
            // A disabled boot player cannot republish its ground, headlight and lake
            // uniforms after this stand. Keep later studies independent of run order.
            var saved=new[]{"_Underbody","_Bonnet","_RoadBeam","_RoadAim","_FloodWind","_RushFocus",
                "_ForgeState","_Forge","_Sounding","_LakeAim"}.ToDictionary(key=>key,key=>Shader.GetGlobalVector(key));
            int tyres=Shader.GetGlobalInteger("_TyresDown");
            var patches=Shader.GetGlobalVectorArray("_TyrePatch");
            var lamps=Shader.GetGlobalVectorArray("_ReefLamps");
            source.gameObject.SetActive(false);
            using var art=new ModelLibrary(player.Art,player.Ochre);
            using var world=new Valley(art.Plans,art);
            var sim=world.Sim;
            var car=world.Rides[GarageDesigns.Keel];
            var bindings=new JetOutlets();
            var pack=Object.Instantiate(source.Find("pack"),player.transform,false);
            var obj=new GameObject("Outlet audio");
            obj.AddComponent<AudioSource>().enabled=false;
            var audio=obj.AddComponent<MotorAudio>();
            audio.Sockets=bindings;
            var monitor=new Monitor();
            var result=new Emission { lift=study.lift };
            Fitting left=null,right=null;
            JetOutlets.Port L() => bindings.Jet(left);
            JetOutlets.Port R() => bindings.Jet(right);

            void Bind()
            {
                bindings.Clear();
                foreach(var part in car.Parts.Where(p=>p.Type==GarageDesigns.Jet))
                {
                    var key=part.Center.x<0?"L":"R";
                    if(key=="L") left=part;
                    else right=part;
                    var stock=car.Root.Cast<Transform>().Single(t=>
                        Vector3.Distance(t.localPosition,part.Center)<.001f &&
                        t.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh==art.Shape(GarageView.Model(car.Design,part)));
                    var renderer=stock.GetComponent<MeshRenderer>();
                    renderer.enabled=false;
                    var rig=Object.Instantiate(source.Find("jet_"+key),stock,false);
                    rig.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    var paint=new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(paint);
                    rig.GetComponent<MeshRenderer>().SetPropertyBlock(paint);
                    bindings.Bind(part,rig.Find("exhaust_"+key));
                }
                bindings.BindPack(pack.Find("pack_L"),pack.Find("pack_R"));
                Assert.That(Vector3.Distance(car.Root.InverseTransformPoint(R().Position),
                    GarageDesigns.Nozzle(right)+Vector3.up*study.lift),Is.LessThan(.0002f));
                Assert.That(Vector3.Distance(car.Root.InverseTransformPoint(L().Position),
                    GarageDesigns.Nozzle(left)),Is.LessThan(.0002f));
            }

            try
            {
                using var effects=new Slipstream(player.Dust,pack,player.Ochre,lens.transform) { Sockets=bindings };
                using var lake=new LakeView(player.transform,lens.transform,player.Ochre,player.Dust,pack,art,player.ForgeModel) { Sockets=bindings };
                pack.gameObject.SetActive(false);
                car.Place(new Pose(new Vector3(6,0,12),Quaternion.identity));
                world.Step(Board(world,car));
                Assert.That(sim.Driver,Is.True);
                Bind();
                result.original=right.Id;
                var slope=Quaternion.Euler(0,0,24);
                var centre=(GarageDesigns.Nozzle(right)+GarageDesigns.Nozzle(left))*.5f;
                var aim=new Vector3(110,0,1000);
                var eye=aim;
                void Present(bool paused=false)
                {
                    var before=(sim.Tick,car.Body.Position,car.Body.Velocity,car.Body.Rotation,car.Body.AngularVelocity);
                    effects.Render(sim,(int)sim.Tick,world.Rocks,paused?0:DriveSimulation.TickDelta);
                    lake.Present(world);
                    audio.Follow(world,0,paused);
                    monitor.Tick(audio);
                    Assert.That((sim.Tick,car.Body.Position,car.Body.Velocity,car.Body.Rotation,car.Body.AngularVelocity),Is.EqualTo(before));
                }
                // Move a test stand through the waterline. The actual boost command still
                // runs on the live fittings. Only the stand's starting pose is prescribed.
                void Step(float y,bool burn=true)
                {
                    aim.y=y;
                    car.Place(new Pose(aim-slope*centre,slope));
                    world.Step(new DriveInput { Boost=burn,Throttle=1 });
                    Assert.That(sim.Active,Is.SameAs(car));
                    Assert.That(car.Motion.Boosting,Is.EqualTo(burn));
                    car.Pose(1,0);
                    eye=aim+new Vector3(3.18f,.71f,-4.5f);
                    lens.transform.position=eye;
                    lens.transform.LookAt(aim);
                    Present();
                }
                var focus=new Vector3(0,.30f,-.30f);
                IEnumerator Snap(int index)
                {
                    frame=index;
                    yield return Capture(eye,aim+focus,40);
                }

                bool film=Environment.GetEnvironmentVariable("DRYWAKE_TRIAL_FRAMES")=="1";
                int tick=0;
                if(film) File.WriteAllText(Path.Combine(folder,"flow.fps"),"20");
                IEnumerator Sweep(int ticks,float from,float to,bool on=true)
                {
                    for(int i=1;i<=ticks;i++)
                    {
                        Step(Mathf.Lerp(from,to,i/(float)ticks),on);
                        if(++tick%3==0 && film)
                            yield return Capture(eye,aim+focus,40,$"flow{tick/3-1:D4}.png");
                    }
                }

                yield return Sweep(12,1.4f,1.4f,false);
                Assert.That(audio.JetGain,Is.Zero);
                yield return Snap(0);
                yield return Sweep(3,1.4f,1.4f);
                Assert.That(R().Flame,Is.InRange(.01f,.99f));
                yield return Snap(1);
                yield return Sweep(27,1.4f,1.4f);
                Assert.That(R().Flame,Is.EqualTo(1));
                result.dry=audio.JetGain;
                Assert.That(result.dry,Is.EqualTo(.105f).Within(.0001f));
                yield return Snap(2);
                yield return Sweep(1,1.4f,1.4f,false);
                Assert.That(R().Flame,Is.InRange(.01f,.999f));
                yield return Sweep(41,1.4f,0);
                Assert.That(L().Wet && !R().Wet,Is.True);
                Assert.That(L().Flame+R().Bubbles,Is.Zero);
                Assert.That(R().Flame,Is.Positive);
                result.bubbles=L().Bubbles;
                Assert.That(result.bubbles,Is.Positive);
                result.mixed=audio.JetGain;
                Assert.That(result.mixed,Is.EqualTo(L().Gain+R().Gain).Within(.0001f));
                yield return Snap(3);
                Present(true);
                Assert.That(audio.JetGain,Is.Zero);
                Assert.That(L().Bubbles,Is.Zero);
                yield return Sweep(45,0,-1.7f);
                Assert.That(L().Flame+R().Flame,Is.Zero);
                Assert.That(R().Bubbles,Is.Positive);
                result.wet=audio.JetGain;
                Assert.That(result.wet,Is.InRange(.001f,result.mixed-.001f));
                Assert.That(result.mixed,Is.LessThan(result.dry));
                yield return Snap(4);
                Assert.That(car.Strike(car.Body.Transform(right.Center),right.Health+1,world),Is.True);
                yield return null;
                yield return Sweep(21,-1.7f,-1.7f);
                Assert.That(R().Bubbles+R().Flame+R().Gain,Is.Zero);
                Assert.That(L().Bubbles,Is.Positive);
                result.afterCut=audio.JetGain;
                Assert.That(result.afterCut,Is.EqualTo(L().Gain).Within(.0001f).And.Positive);
                yield return Snap(5);

                car.Restore();
                yield return null;
                Bind();
                result.repaired=right.Id;
                Assert.That(result.repaired,Is.Not.EqualTo(result.original));
                car.Place(new Pose(new Vector3(6,0,12),Quaternion.identity));
                world.Step(default);
                if(sim.OnFoot) world.Step(Board(world,car));
                Step(1.4f);
                result.cold=R().Flame;
                Assert.That(result.cold,Is.InRange(.001f,.1f));
                Assert.That(sim.Exit(true),Is.True);
                pack.gameObject.SetActive(true);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Assert.That(Vector3.Distance(bindings.Pack(sign).Position,TurbineTrail.Port(pack,sign)),Is.LessThan(.0002f));
                    Assert.That(Vector3.Dot(bindings.Pack(sign).Direction,-pack.up),Is.GreaterThan(.999f));
                }
                for(int i=0;i<36;i++)
                {
                    sim.Diver.Position=new Vector3(120,i<18 ? 3 : -4,1000);
                    sim.Diver.Velocity=Vector3.zero;
                    world.Step(new DriveInput { Boost=true,Jump=true });
                    pack.position=sim.Diver.Position;
                    Present();
                    if(i==17) Assert.That(bindings.Pack(1).Flame,Is.Positive);
                }
                result.packBubbles=bindings.Pack(1).Bubbles;
                Assert.That(result.packBubbles,Is.Positive);
                Assert.That(bindings.Pack(1).Flame,Is.Zero);
                Assert.That(audio.JetGain,Is.Positive);
                audio.Follow(world,0,true);
                for(int i=0;i<60;i++) monitor.Tick(audio);
                result.mutedTail=audio.JetSpool;
                Assert.That(result.mutedTail,Is.LessThan(.00025f));
                bindings.Clear();
                Assert.That(bindings.Gain(sim,false),Is.Zero);
                monitor.Save(Path.Combine(folder,"mix.wav"));
                File.WriteAllText(Path.Combine(folder,"outlets.json"),JsonUtility.ToJson(result,true));
            }
            finally
            {
                bindings.Clear();
                Object.Destroy(obj);
                Object.Destroy(pack.gameObject);
                foreach(var pair in saved) Shader.SetGlobalVector(pair.Key,pair.Value);
                Shader.SetGlobalInteger("_TyresDown",tyres);
                if(patches is {Length:>0}) Shader.SetGlobalVectorArray("_TyrePatch",patches);
                if(lamps is {Length:>0}) Shader.SetGlobalVectorArray("_ReefLamps",lamps);
            }
        }
    }
}
#endif

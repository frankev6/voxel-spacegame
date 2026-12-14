#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode.App
{
    // Only tools/try supplies a request. All revisions use the same frozen light and camera.
    public sealed partial class DrywakeTrialTests
    {
        [Serializable]
        sealed class Node
        {
            public string path="";
            public float[] p=null,q=null,expected=null;
            public bool hidden=false;

            internal void Apply(Transform root)
            {
                var t=root.Find(path);
                Assert.That(t,Is.Not.Null,path);
                t.gameObject.SetActive(!hidden);
                t.SetLocalPositionAndRotation(new Vector3(p[0],p[1],p[2]),new Quaternion(q[0],q[1],q[2],q[3]));
                var actual=root.InverseTransformPoint(t.position);
                Assert.That(Vector3.Distance(actual,new Vector3(expected[0],expected[1],expected[2])),
                    Is.LessThan(.0002f),path);
            }
        }

        [Serializable]
        sealed class Frame { public Node[] nodes=null; }

        [Serializable]
        sealed class Study
        {
            public string file = "", sha = "", sourceSha256 = "";
            public float span = 0, offset = 0, lift = 0;
            public TrialFit[] parts = null;
            public Site site = null;
            public Frame[] frames = null;
        }

        [Serializable]
        sealed class Request
        {
            public string id = "", subject = "", scenario = "", stockSha256 = "";
            public Study[] cases = null;
        }

        [Serializable]
        sealed class Batch { public string[] folders=null; }

        Scene yard;
        Camera lens;
        RenderTexture target;
        Texture2D sheet;
        DrywakePlayer player;
        string folder;
        int frame;
        const int Width = 1280, Height = 720;

        [Test]
        public void WorkshopRejectsIntrusionInEitherOrder()
        {
            var art=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/App/Drywake/Art.bytes");
            using var car=new MotorPool(GarageDesigns.Keel,ModelLibrary.ReadDesigns(art)[GarageDesigns.Keel]);
            TrialFit.VerifyReservations(car);
        }

        [UnityTest]
        public IEnumerator Stage()
        {
            string data=Environment.GetEnvironmentVariable("DRYWAKE_TRIAL");
            if (string.IsNullOrEmpty(data)) Assert.Ignore("Run tools/try with a study.");
            var batch=JsonUtility.FromJson<Batch>(data);
            Assert.That(batch.folders,Is.Not.Empty);
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            yard = SceneManager.GetSceneByBuildIndex(0);
            yield return null;
            foreach (var root in yard.GetRootGameObjects())
                if (root.TryGetComponent<DrywakePlayer>(out var p)) player = p;
            Assert.That(player, Is.Not.Null);
            lens = player.transform.Find("Driver").GetComponent<Camera>();
            yield return null;
            yield return null;
            player.enabled = false;
            target = new RenderTexture(Width,Height,24);
            lens.targetTexture = target;
            // Share only the frozen backdrop. Each request owns its simulation and study models.
            foreach(var path in batch.folders)
            {
                folder=path;
                frame=0;
                yield return StageStudy();
                Object.Destroy(sheet);
                sheet=null;
                yield return null;
            }
        }

        IEnumerator StageStudy()
        {
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(Path.Combine(folder, "request.json")));
            Assert.That(request.id, Is.EqualTo(Path.GetFileName(folder)));
            Assert.That(request.cases.Length, Is.InRange(1,3));
            bool motion=request.scenario is "outlets" or "works" || request.cases[0].frames?.Length>0;
            sheet = new Texture2D(Width/2*(motion ? 3 : request.cases.Length), motion ? Height : Height/2,
                                  TextureFormat.RGB24,false);
            foreach (var entry in request.cases)
            {
                Assert.That(entry.file, Is.EqualTo($"Assets/KitTrial-{request.id}/{frame}.dwmodel"));
                using (var digest = SHA256.Create())
                {
                    var hash = digest.ComputeHash(File.ReadAllBytes(entry.file));
                    Assert.That(BitConverter.ToString(hash).Replace("-","").ToLowerInvariant(), Is.EqualTo(entry.sha));
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(entry.file);
                Assert.That(model, Is.Not.Null,entry.file);
                Assert.That(model.GetComponentsInChildren<MeshRenderer>().Length, Is.Positive);
                var prop = Object.Instantiate(model);
                try
                {
                    if (request.scenario == "works")
                        yield return Crossing(prop.transform,entry.site);
                    else if (request.scenario == "keel")
                        yield return Keel(prop.transform, entry, request.stockSha256);
                    else if (request.scenario=="outlets")
                        yield return Outlets(prop.transform,entry);
                    else
                    {
                        Assert.That(request.scenario, Is.EqualTo("yard"));
                        yield return Yard(prop.transform,entry.span,entry.frames);
                    }
                }
                finally { Object.Destroy(prop); }
                frame++;
                yield return null;
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder,"sheet.png"),sheet.EncodeToPNG());
            File.WriteAllText(Path.Combine(folder,"receipt"),request.id);
        }

        IEnumerator Yard(Transform root,float span,Frame[] samples)
        {
            if (span>0)
            {
                var body = root.Find("body");
                Vector3 At(string key) => body.Find(key).localPosition;
                Assert.That(Vector3.Distance(At("wheel_L"),new Vector3(-span,.16f,0)),Is.LessThan(.0001f));
                Assert.That(Vector3.Distance(At("wheel_R"),new Vector3(span,.16f,0)),Is.LessThan(.0001f));
                Assert.That(Vector3.Distance(At("cargo"),new Vector3(0,.82f,0)),Is.LessThan(.0001f));
            }
            root.SetPositionAndRotation(new Vector3(6,.01f,12),Quaternion.Euler(0,305,0));
            var renderers=root.GetComponentsInChildren<MeshRenderer>();
            var bounds=renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var aim=span>0 ? root.TransformPoint(-.042f,.44f,0) : bounds.center;
            var eye=span>0 ? root.TransformPoint(1.5f,1.49f,-3.1f) :
                aim+root.TransformDirection(new Vector3(.5f,.4f,-1).normalized)*bounds.extents.magnitude*3.1f;
            float fov=span>0 ? Camera.FocalLengthToFieldOfView(48,36f*9/16) : 40;
            if(samples==null || samples.Length==0)
            {
                yield return Capture(eye,aim,fov);
                yield break;
            }
            Assert.That(samples.Length,Is.EqualTo(6));
            for(int i=0;i<samples.Length;i++)
            {
                frame=i;
                foreach(var node in samples[i].nodes) node.Apply(root);
                yield return Capture(eye,aim,fov);
            }
        }

        IEnumerator Capture(Vector3 eye,Vector3 aim,float fov,string extra=null)
        {
            lens.transform.position=eye;
            lens.transform.LookAt(aim);
            lens.fieldOfView=fov;
            int ink=player.Lighting.InkFrames;
            yield return null;
            yield return null;
            Assert.That(player.Lighting.InkFrames,Is.GreaterThan(ink),"No rendered game frame");
            var prior=RenderTexture.active;
            var image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            var tile=RenderTexture.GetTemporary(Width/2,Height/2,0);
            try
            {
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,Width,Height),0,0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder,extra??$"{frame}.png"),image.EncodeToPNG());
                if(extra!=null) yield break;
                Graphics.Blit(target,tile);
                RenderTexture.active=tile;
                sheet.ReadPixels(new Rect(0,0,Width/2,Height/2),frame%3*(Width/2),sheet.height-(1+frame/3)*(Height/2));
            }
            finally
            {
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(tile);
                Object.Destroy(image);
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (lens) lens.targetTexture=null;
            if (target) Object.Destroy(target);
            if (sheet) Object.Destroy(sheet);
            if (yard.IsValid() && yard.isLoaded) yield return SceneManager.UnloadSceneAsync(yard);
        }
    }
}
#endif

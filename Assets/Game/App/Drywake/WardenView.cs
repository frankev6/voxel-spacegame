using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Game.App.Drywake.GarageDesigns;

namespace Game.App.Drywake
{
    internal sealed partial class MotorPool
    {
        internal Transform TurretHead(Fitting part) =>
            models.TryGetValue(part,out var model) ? part.Type==Rift ? model : model.GetChild(0) : null;
    }

    // A single dynamic ribbon batch for both sides of the encounter.
    internal sealed class WardenView : System.IDisposable
    {
        readonly Transform[] drones=new Transform[3];
        readonly List<Vector3> vertices=new List<Vector3>(1024);
        readonly List<Color> colors=new List<Color>(1024);
        readonly List<int> triangles=new List<int>(1536);
        readonly Material material;
        readonly Mesh mesh;
        readonly Transform lens;
        readonly Color amber=new Color(1,.25f,.025f), cyan=new Color(.05f,.75f,1);
        Transform previous;
        Quaternion rest;

        internal WardenView(Transform root,Transform camera,ModelLibrary art,Material dust)
        {
            lens=camera;
            var obj=new GameObject("Warden trails");
            obj.transform.SetParent(root,false);
            mesh=new Mesh {name="Patrol traces"};
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            material=new Material(dust);
            material.SetFloat("_Print",7);
            renderer.sharedMaterial=material;
            for (int i=0;i<drones.Length;i++)
            {
                var drone=drones[i]=new GameObject("Warden").transform;
                drone.SetParent(root,false);
                art.Show("22",drone,Vector3.zero,1);
                art.Show("19Head",drone,new Vector3(0,.18f,.46f));
                art.Show("tail",drone,new Vector3(0,0,.59f)).localScale=Vector3.one*2;
                for (int j=-1;j<=1;j+=2)
                {
                    var strut=art.Show("12",drone,new Vector3(.87f*j,0,0),2);
                    strut.localRotation=Quaternion.Euler(0,90,0);
                    var pod=art.Show("17",drone,new Vector3(1.35f*j,0,0),1);
                    pod.localRotation=Quaternion.Euler(0,0,16*j);
                    art.Show("2",drone,new Vector3(1.3f*j,.52f,0),2);
                }
                drone.gameObject.SetActive(false);
            }
        }

        void Strip(Vector3 a, Vector3 b, Vector3 half, Color color)
        {
            int n=vertices.Count;
            vertices.Add(a-half); vertices.Add(a+half);
            vertices.Add(b+half); vertices.Add(b-half);
            for (int i=0;i<4;i++) colors.Add(color);
            triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
            triangles.Add(n+2); triangles.Add(n+3); triangles.Add(n);
        }

        void Light(Vector3 a,Vector3 b,float width,Color color)
        {
            var half=Vector3.Cross(lens.position-a,b-a).normalized*width;
            var haze=color;
            haze.a*=.14f;
            Strip(a,b,half*3.8f,haze);
            Strip(a,b,half*1.9f,haze);
            Strip(a,b,half,color);
            color.r+=.65f; color.g+=.65f; color.b+=.65f;
            Strip(a,b,half*.33f,color);
        }

        void Sparks(Vector3 p,float time,float size)
        {
            for (int j=0;j<15;j++)
            {
                var v=new Vector3(Mathf.Cos(j*2.4f),Mathf.Sin(j*2.4f),Mathf.Sin(j*4.2f));
                var a=p+size*(v*(time*(2+j%4)) - Vector3.up*(time*time*3));
                Light(a,a+v*(size*.55f*(1-time)),.055f*(1-time),amber);
            }
        }

        internal void Present(WardenFlight f,float blend)
        {
            bool clear=vertices.Count!=0;
            vertices.Clear(); colors.Clear(); triangles.Clear();
            var head=f.Owner!=null && f.Mount!=null ? f.Owner.TurretHead(f.Mount) : null;
            if (previous!=head)
            {
                if (previous) previous.localRotation=rest;
                previous=head;
                if (head) rest=head.localRotation;
            }
            if (head)
            {
                head.rotation=Quaternion.LookRotation(f.Direction,f.Owner.Root.up);
                var source=head.TransformPoint(WardenFlight.Port(f.Mount.Type));
                if (f.Charging)
                {
                    float t=f.Age/(float)WardenFlight.Charge;
                    float radius=2.45f*(1-Mathf.SmoothStep(0,1,t*1.25f));
                    for (int i=0;i<6;i++)
                    {
                        float angle=(i/3f+t)*Mathf.PI;
                        var spoke=head.right*Mathf.Cos(angle)+head.up*Mathf.Sin(angle);
                        Light(source+spoke*.09f,f.End+spoke*radius,.023f,amber);
                    }
                    for (int i=0;i<32;i++)
                    {
                        Vector3 Rim(int n)
                        {
                            float a=n*Mathf.PI/16;
                            return f.End+(head.right*Mathf.Cos(a)+head.up*Mathf.Sin(a))*(radius+.35f)-head.forward*.16f;
                        }
                        Light(Rim(i),Rim(i+1),.045f,amber);
                    }
                }
                if (f.Burning) Light(source,f.End,.145f+.022f*Mathf.Sin(f.Age*1.9f),amber);
                if (f.Beam>0) Light(source,f.End,.12f*f.Beam/8,cyan);
            }
            foreach (var shot in f.Shots)
            {
                if (shot.Ticks==0) continue;
                var p=shot.Ticks==49 ? shot.Position : shot.Position-shot.Step*(1-blend);
                if (shot.Ticks<49) Light(p-shot.Step,p,.125f,amber);
                Light(p-lens.right*.17f,p+lens.right*.17f,.12f,amber);
            }
            if (f.Hit>0) Sparks(f.Impact,1-f.Hit/9f,.51f);
            for (int i=0;i<drones.Length;i++)
            {
                var d=f.Wing[i];
                var model=drones[i];
                if (model.gameObject.activeSelf!=(d.Health>0)) model.gameObject.SetActive(d.Health>0);
                if (d.Fragments>0) Sparks(d.DownAt,1-d.Fragments/42f,1.75f);
                if (d.Health<=0) continue;
                var delta=f.Owner.Centre-d.Position;
                model.SetPositionAndRotation(d.Position,Quaternion.LookRotation(delta));
                for (int j=-1;j<=1;j+=2)
                {
                    var tip=model.TransformPoint(new Vector3(j*1.45f,-.4f,0));
                    Light(tip,tip-model.up*.53f,.085f,cyan);
                }
                var red=new Color(1,.024f,.035f);
                var eye=model.TransformPoint(new Vector3(0,.06f,.71f));
                Light(eye-model.right*.38f,eye+model.right*.38f,.12f,red);
                if (d.Delay<=45) Light(eye,d.Mark,.009f+.015f*(1-d.Delay/45f),red);
                if (d.Delay>201 && d.Delay<=210 && d.Flash!=default) Light(eye,d.Flash,.083f,red);
                if (d.Health<100)
                {
                    var a=d.Position+lens.up*1.32f-lens.right*1.2f;
                    Light(a,a+lens.right*2.4f,.066f,Color.black);
                    Light(a,a+lens.right*(2.4f*d.Health/100),.066f,red);
                }
            }
            if (clear || vertices.Count>0) mesh.Clear();
            if (vertices.Count==0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}

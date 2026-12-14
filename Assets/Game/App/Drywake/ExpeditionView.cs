using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    internal sealed class ExpeditionView : System.IDisposable
    {
        readonly Transform lens;
        readonly Transform[] herd=new Transform[2];
        readonly Mesh shapes, lights;
        readonly Material mist;
        readonly List<Vector3> points=new List<Vector3>(2048);
        readonly List<Color> colors=new List<Color>(2048);
        readonly List<int> faces=new List<int>(3072);
        readonly MeshRenderer glow;

        internal ExpeditionView(Transform root,Transform camera,Material metal,Material dust)
        {
            lens=camera;
            shapes=Saltback.Build();
            for (int i=0;i<2;i++)
            {
                var animal=new GameObject(i==0?"Saltback":"Yearling");
                herd[i]=animal.transform;
                herd[i].SetParent(root,false);
                herd[i].localScale=Vector3.one*(i==0?1:.42f);
                animal.AddComponent<MeshFilter>().sharedMesh=shapes;
                animal.AddComponent<MeshRenderer>().sharedMaterial=metal;
                animal.SetActive(false);
            }
            var obj=new GameObject("Wind lamps, brine and salt spray");
            obj.transform.SetParent(root,false);
            lights=new Mesh {name="Expedition lights"};
            lights.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=lights;
            glow=obj.AddComponent<MeshRenderer>();
            glow.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            mist=new Material(dust);
            mist.SetFloat("_Print",7);
            glow.sharedMaterial=mist;
        }

        void Glint(Vector3 centre,float width,float height,Color color)
        {
            Vector3 x=lens.right*width,y=lens.up*height;
            int n=points.Count;
            points.Add(centre-x); points.Add(centre+y);
            points.Add(centre+x); points.Add(centre-y);
            for (int i=0;i<4;i++) colors.Add(color);
            faces.Add(n); faces.Add(n+1); faces.Add(n+2);
            faces.Add(n); faces.Add(n+2); faces.Add(n+3);
        }

        void Pulse(Vector3 p,float v,float size)
        {
            if (v<=0) return;
            p+=.25f*(lens.position-p).normalized;
            Glint(p,size*2.8f,size*2.8f,new Color(.02f,.72f,1,.11f*v));
            Glint(p,size*4,size*.09f,new Color(.24f,.86f,1,.56f*v));
            Glint(p,size*.61f,size,new Color(.62f,1,1,v));
        }

        void Passage(Expeditions j,float blend)
        {
            for (int i=0;i<2;i++)
            {
                float t=Expeditions.Progress(j.Answer-1+blend,i);
                Transform body=herd[i];
                bool visible=t>0 && t<1;
                if (body.gameObject.activeSelf!=visible) body.gameObject.SetActive(visible);
                if (!visible) continue;
                float size=body.localScale.x;
                Vector3 p=Expeditions.Breach(t,i);
                body.position=p;
                body.rotation=Quaternion.Euler(13*Sin(2*PI*t),5*Sin(PI*t),-33*Cos(PI*t));
                // Arc of grains thrown out by the submerged tail and falling away astern.
                for (int k=0;k<190;k++)
                {
                    float h=Repeat(t*6+k*.61803f,1);
                    float side=Sin(k*7.13f);
                    float lag=Max(0,t-.14f*h);
                    Vector3 q=Expeditions.Breach(lag,i);
                    float spray=Clamp01(1-Abs(q.y-26)/16);
                    if (spray<=0) continue;
                    q.x+=size*(13+side*15+h*13);
                    q.y=24+size*(4+9*Abs(Cos(k)))*4*h*(1-h);
                    q.z+=size*(5+12*h)*Sin(k*4.72f);
                    float r=size*(.12f+.67f*h)*(1+side*.5f);
                    Glint(q,r*1.6f,r,new Color(.91f,.66f,.39f,.63f*spray*(1-h)));
                }
            }
        }

        internal int DripGlints { get; private set; }

        internal void Present(Valley world,float blend)
        {
            var j=world.Journeys;
            points.Clear(); faces.Clear(); colors.Clear();
            Passage(j,blend);
            if ((lens.position-BoneChoir.Stage).sqrMagnitude<200*200)
            {
                for (int i=0;i<9;i++)
                {
                    Vector3 post=BoneChoir.Post(i);
                    if (world.Rocks.Solid(post)) Pulse(post,j.Voice(i%3),.38f);
                }
                for (int i=0;i<3;i++)
                    Pulse(BoneChoir.Horn(i)-Vector3.forward*.6f,j.Voice(i),1.1f);
            }
            DripGlints=0;
            if (j.Water)
            {
                int first=points.Count;
                Vector3 p=j.Leak;
                float t=(world.Sim.Tick%60+blend-1)/60f;
                if (t<.63f)
                    Glint(p-Vector3.up*(.14f+5*t*t),.047f,.065f+t*.15f,new Color(.29f,.93f,1,.93f));
                else
                {
                    float f=(t-.63f)/.37f;
                    for (int i=0;i<13;i++)
                    {
                        Vector3 q=p+new Vector3(.46f*f*Sin(i*7),-2.05f+f*(1-f),.46f*f*Cos(i*7));
                        Glint(q,.07f,.02f,new Color(.52f,.89f,1,1-f));
                    }
                }
                DripGlints=(points.Count-first)/4;
            }
            glow.enabled=points.Count>0;
            if (!glow.enabled) return;
            lights.Clear();
            lights.SetVertices(points);
            lights.SetColors(colors);
            lights.SetTriangles(faces,0);
        }

        public void Dispose()
        {
            Object.Destroy(shapes);
            Object.Destroy(lights);
            Object.Destroy(mist);
        }
    }
}

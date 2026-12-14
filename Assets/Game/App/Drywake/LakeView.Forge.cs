using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    // The skull straddles the playable opening. Only the jaws, pupils and
    // gills move. Keep the passage and wreckage in fixed world space.
    internal sealed partial class LakeView
    {
        Transform crown,mandible;
        readonly Transform[] eyes=new Transform[8];
        readonly Transform[] gills=new Transform[2];
        readonly Transform[] finds=new Transform[Forge.Finds];
        static readonly Color32 Rust=Shell(0xb44627), Clay=Shell(0xe6753b), Soot=Shell(0x271b32);
        static readonly Color32 Bone=Shell(0xffdea0), Blood=Shell(0x662133), Coal=Shell(0x131225);
        static readonly Color32 Ember=Pore(0xff5320), Gold=Pore(0xffc061), Frost=Pore(0x58fff9);
        readonly Vector3[] vents=new Vector3[13];
        const int Chitin=10, Lumen=11;

        static Color32 Shell(int hex) => Ink(hex,Chitin);
        static Color32 Pore(int hex) => Ink(hex,Lumen);

        void BuildForge(ModelLibrary models,GameObject animal)
        {
            BuildPassage();
            BuildWrecks(models);
            var skull=Object.Instantiate(animal,root,false).transform;
            skull.SetPositionAndRotation(Forge.Face,Quaternion.Euler(0,180,0));
            foreach(var renderer in skull.GetComponentsInChildren<MeshRenderer>())
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            crown=skull.Find("upper");
            mandible=skull.Find("lower");
            for(int i=0;i<gills.Length;i++)
            {
                int side=i*2-1;
                gills[i]=skull.Find("gill"+side);
                for(int k=0;k<4;k++) eyes[i*4+k]=skull.Find("iris"+side+"_"+k);
            }
            for(int i=0;i<vents.Length;i++)
                vents[i]=skull.Find("carapace/vent"+i).position;
        }

        void AnimateForge(DriveSimulation s)
        {
            var maw=s.Maw;
            var lift=Vector3.up*(Forge.Lift*maw.Aperture);
            crown.localPosition=lift;
            mandible.localPosition=-lift;
            float breath=Sounding.Breath(s.Tick);
            for(int i=0;i<eyes.Length;i++)
            {
                float alert=SmoothStep(0,1,InverseLerp(.06f+.09f*(i%4),.8f,maw.Alert));
                eyes[i].localScale=new Vector3(1,alert,.4f+.6f*alert);
            }
            for(int i=0;i<gills.Length;i++)
                gills[i].localRotation=Quaternion.AngleAxis((2*i-1)*(3*breath+9*maw.Alert),Vector3.up);
            for(int i=0;i<finds.Length;i++)
            {
                bool show=!maw.Owned(i);
                if(finds[i].gameObject.activeSelf!=show) finds[i].gameObject.SetActive(show);
                if(show) finds[i].position=Forge.Find(i)+Vector3.up*(.13f+.077f*Sin(s.Tick*.05f+i));
            }
        }

        void VentBubbles(float t,Vector3 eye,float strength)
        {
            for(int i=0;i<420;i++)
            {
                float age=Repeat(.37f*t+Rand(i+138),1);
                var p=vents[i%vents.Length];
                p+=new Vector3(Sin(i+t)*4,13+Rand(i+534)*15,Cos(i-t)*5)*age;
                float a=strength*InverseLerp(105,33,(eye-p).magnitude)*(1-age*age);
                float r=.05f+.24f*Rand(i+293);
                if(a>0) Glint(p,r,1.39f*r,new Color(1,.27f,.044f,a),1);
            }
        }
    }
}

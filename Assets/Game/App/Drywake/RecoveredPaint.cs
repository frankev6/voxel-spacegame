using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class DriveSimulation
    {
        internal int Colours { get; private set; }
        internal int NearbyFind { get; private set; }
        internal bool Exposed { get; private set; }
        internal float Wave { get; private set; }
        uint lastWave;

        // The quarry's sorting field is local to the wreck. A jet hop clears it.
        // Its timing and the shader's expanding band both follow the fixed tick.
        void Pulse()
        {
            Wave=0;
            var delta=Diver.Position-LostFreight.Beacon;
            if (delta.sqrMagnitude>80*80 || (Colours&4)!=0 ||
                !world.Rocks.Transmitter) return;
            Wave=(Tick%210)*.09375f;
            if (!OnFoot || OnDeck || Diver.Position.y>1.12f || Diver.Position.y<-.6f ||
                lastWave==Tick/210+1 || Wave<1.5f || Wave>15) return;
            delta.y=0;
            float d=delta.magnitude;
            if (Mathf.Abs(d-Wave)>.42f) return;
            var from=LostFreight.Beacon+Vector3.up*.85f+delta.normalized*1.65f;
            var reach=Diver.Position+Vector3.up*.85f-from;
            if (world.Trace(from,reach.normalized,reach.magnitude-.1f,out _)) return;
            lastWave=Tick/210+1;
            Diver.Velocity=delta.normalized*12+Vector3.up*6;
            DiverGrounded=false;
            Say("Sorting pulse   /   Jump the ring");
        }

        internal void UnlockEnamel(int id) => Colours|=1<<id;

        internal void Explore(bool paint)
        {
            Pulse();
            NearbyFind=0;
            Exposed=false;
            for (int id=1;id<=LostFreight.Count;id++)
            {
                if ((Colours&(1<<id))!=0) continue;
                Vector3 at=LostFreight.Seam(id);
                Vector3 delta=at-Diver.Position;
                if (delta.sqrMagnitude>13*13) continue;
                NearbyFind=id;
                Exposed=!world.Rocks.Solid(at);
                if (!OnFoot || !Exposed || delta.sqrMagnitude>3.4f*3.4f) break;
                var reach=delta-Vector3.up*1.2f;
                if (world.Trace(at-reach,reach.normalized,reach.magnitude,out _)) break;
                Colours|=1<<id;
                NearbyFind=0;
                Say(LostFreight.Name(id)+" enamel   /   C in the driver's seat");
                break;
            }
            if (!paint || !Driver) return;
            if (Colours==0) { Say("Find enamel inside striped wreck lockers"); return; }
            int next=Active.Enamel;
            do next=(next+1)%(LostFreight.LastFinish+1);
            while (next!=0 && (Colours&(1<<next))==0);
            Active.Coat(next);
            Say(Active.Name+"   /   "+LostFreight.Name(next));
        }
    }

    internal sealed partial class Badlands
    {
        internal Vector4 LockerLight(Vector3 viewer)
        {
            for (int id=1;id<=LostFreight.Count;id++)
            {
                var p=LostFreight.Seam(id)+new Vector3(0,.75f,-1.25f);
                if ((viewer-p).sqrMagnitude<65*65 && works.TintAt(p)==Switchyard.Cold)
                    return new Vector4(p.x,p.y,p.z-.45f,1);
            }
            return default;
        }

        internal bool Transmitter => works.TintAt(LostFreight.Beacon)==Switchyard.Marker;
    }

    internal sealed partial class MotorPool
    {
        internal int Enamel { get; private set; }

        // Override primary enamel only. Keeping the factory swatch and all local
        // wear coordinates intact makes reverting and replacing parts lossless.
        internal void Coat(int enamel)
        {
            Enamel=enamel;
            if (Root!=null) Coat(Root);
        }

        void Coat(Transform model)
        {
            var properties=new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.GetPropertyBlock(properties);
                properties.SetFloat("_Recovered",Enamel);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // The intake itself is the switch. A repair can silence the skull again.
    // The herd is a distant sighting, with no ride, AI or saved quest state.
    internal sealed class Expeditions
    {
        internal static Vector3 Spur(Vector3 p) => p.x> -391 || p.x> -515 && p.z> -350 ?
            new Vector3(-404,45,-380) : p.x> -707 && p.z> -435 ? new Vector3(-730,45,-380) :
            p.z> -462 ? new Vector3(-734,42,-470) : new Vector3(-660,50,-470);
        internal static readonly Vector3 Spillway=new Vector3(-364,-2.6f,461);
        internal static readonly Vector3 Ribs=new Vector3(480,24,327);
        internal const int Measure=360, Passage=600;
        internal int Beat { get; private set; }
        internal int Answer { get; private set; } = -1;
        internal bool Open { get; private set; }
        internal bool Water { get; private set; }
        internal Vector3 Leak { get; set; } = HighWaterMark.Leak;
        internal string Hint { get; private set; }
        internal string Inscription { get; private set; }
        internal int Calls { get; private set; }
        int rest, horns;

        internal float Voice(int i)
        {
            if ((horns & (1<<i))==0 || (i==2 && !Open)) return 0;
            int t=Beat-i*72;
            return t<=0 ? 0 : Clamp01(t/9f)*Clamp01((118-t)/85f);
        }

        internal void Step(Valley valley)
        {
            var sim=valley.Sim;
            Vector3 p=sim.Diver.Position;
            var rocks=valley.Rocks;
            Hint=Inscription=null;
            if (sim.OnFoot)
            {
                // The writing belongs to the room, rack or platform under it.
                // If that surface is gone, there is nothing left to read.
                var room=new Vector3(-464,56,-470);
                var rack=new Vector3(-615,1,481);
                if (At(room)) Inscription="SCHOOL REGISTER   /   LAST CROSSING\n29 children.  8 houses.  Take the school too.\nLeave one lamp for the return trip.";
                else if (At(rack)) Inscription="BOAT SIX   /   FOURTH BERTH\nStill afloat.  Planted two rows of quince.\nFirst fruit goes up to the school.";
                else if (At(BoneChoir.Shelf) && Calls>0)
                    Inscription="FERRY WATCH   /   NIGHT ORDERS\nHold the crossing after a reply.\nThe small ones always follow.";
                bool At(Vector3 feet) => (p-feet).sqrMagnitude<4.5f*4.5f && rocks.Solid(feet-.125f*Vector3.up);
            }
            if (Answer>=0 && ++Answer>=Passage) { Answer=-1; rest=360; }
            if (rest>0) --rest;
            Beat=(int)(sim.Tick%Measure);
            Water=(p-Leak).sqrMagnitude<100*100 && rocks.Solid(Leak);
            horns=0;
            Open=false;
            if ((p-BoneChoir.Stage).sqrMagnitude<180*180)
            {
                // Probe each horn at its grille, behind the sacrificial plug.
                // The lit mouth and note disappear together when the throat is lost.
                for (int i=0;i<3;i++)
                    if (rocks.Solid(BoneChoir.Horn(i)+Vector3.forward*3.625f)) horns|=1<<i;
                Vector3 plug=BoneChoir.Plug;
                Open=!rocks.Solid(plug) && !rocks.Solid(plug+Vector3.up*.75f)
                    && !rocks.Solid(plug-Vector3.up*.75f);
                bool listening=sim.OnFoot && (p-BoneChoir.Shelf).sqrMagnitude<8*8 && p.y>=BoneChoir.Shelf.y-1;
                if (listening && horns==7 && Open && Beat==216 && Answer<0 && rest==0)
                {
                    Answer=0;
                    Calls++;
                }
                if (horns!=7 && (p-plug).sqrMagnitude<32*32)
                    Hint="Horn damaged   /   Reset playground to restore";
                else if (listening) Hint=Open ? (Answer<0 ? "Listen past the third note" : null) : "Two voices   /   One silent horn below";
                else if ((p-plug).sqrMagnitude<24*24)
                    Hint=Open ? "Three voices   /   Follow the blue lamps up" : "X   Cut the salt from the silent horn";
                else if ((p-Ribs).sqrMagnitude<58*58) Hint="Bone Choir   /   Follow the wind posts";
            }
            else if ((p-Leak).sqrMagnitude<19*19) Hint="Fourth berth   /   Follow the copper";
            else if ((p-HighWaterMark.Seal).sqrMagnitude<12*12 && rocks.Solid(HighWaterMark.Seal))
                Hint="X   Cut the damp salt";
            else if ((p-HighWaterMark.Exit).sqrMagnitude<10*10 && rocks.Solid(HighWaterMark.Exit))
                Hint="X   Open the root shaft";
            else if ((p-new Vector3(-525,61,421)).sqrMagnitude<28*28) Hint="High Water Mark   /   Four berths below";
            else if (sim.OnStreet) Hint="School lane   /   Follow the chalk";
            else if ((p-new Vector3(-660,50,-470)).sqrMagnitude<25*25)
                Hint="Last Crossing   /   Wait at the red bumpers or jump";
            if (Inscription!=null && (Answer<0 || Answer>495)) Hint="Hold Tab   /   Read the inscription";
        }

        // The calf leaves the sand later and follows a shallower arc.
        internal static float Progress(float ticks,int i) => Clamp01((ticks-46-i*116)/(i==0?454:410));
        internal static Vector3 Breach(float t,int i) =>
            new Vector3(559-159*t+14*i,5+Sin(PI*t)*(i==0?42:32),503-19*i+6*Sin(t*PI));
    }
}

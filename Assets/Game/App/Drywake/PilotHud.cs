using UnityEngine;
using UnityEngine.UIElements;

namespace Game.App.Drywake
{
    internal sealed class PilotHud
    {
        readonly Label rig, reading, fuel, notice, keys, menu, aim;
        readonly VisualElement root;
        bool hidden;
        [Game.Core.StaticStateOk("Fixed lookup, populated only at type initialization")]
        internal static readonly int[] Types={0,9,1,2,3,4,5,10,11,12,13,14,6,15,16,25,7,23,8,17,18,22,24};
        [Game.Core.StaticStateOk("Fixed lookup, populated only at type initialization")]
        static readonly string[] Labels={"Cast key","Frame joint","Brick","Slab","Batter","Pier","Plate","Tie",
            "Girder","Gusset","Tower","Grating","All-terrain","Flotation","Blade","Bogie","Cab seat","Saddle",
            "Thruster","Jump bell","Sprint jet","Locker","Lift pad"};

        internal PilotHud(UIDocument document)
        {
            root=document.rootVisualElement;
            rig=root.Q<Label>("rig"); reading=root.Q<Label>("reading"); fuel=root.Q<Label>("fuel");
            notice=root.Q<Label>("notice"); keys=root.Q<Label>("keys"); menu=root.Q<Label>("menu");
            aim=root.Q<Label>("aim");
        }
        // Use the lens, including reverse chase and free look. Bearings never
        // assume that the bonnet points where the driver is looking.
        internal static string Bearing(string name,Vector3 delta,Vector3 forward)
        {
            delta.y=forward.y=0;
            int distance=Mathf.RoundToInt(delta.magnitude);
            if (distance<=3) return name+"   Here";
            float bearing=Vector3.SignedAngle(forward,delta,Vector3.up);
            string side=Mathf.Abs(bearing)<8 ? "Ahead" : Mathf.Abs(bearing)>168 ? "Behind" :
                (bearing<0 ? "Left " : "Right ")+Mathf.RoundToInt(Mathf.Abs(bearing))+"°";
            return name+"   "+distance+" m   "+side;
        }

        internal void Toggle()=>hidden=!hidden;
        internal void Present(Valley world, Ray look, bool build,int block,int turn,Placement at,
            bool paused,bool recovery,bool confirm,bool reduced,bool bearings=false)
        {
            var s=world.Sim;
            root.visible=!hidden || paused;
            if (!root.visible) return;
            menu.style.display=paused ? DisplayStyle.Flex : DisplayStyle.None;
            if (paused)
            {
                string title=(s.Active??s.Last)?.Name??"Diver";
                menu.text=confirm ? "RESET PLAYGROUND\n\nAll edits and damage will be lost.\n\nENTER   Reset everything     ESC   Cancel" :
                    recovery ? "RECOVERY    /    "+title+"\n\n1   Right nearby    2   Return ride to bay\n3   Restore beside me    4   Walk home\n\n5   Reset whole playground…     ESC   Back" :
                    "DRYWAKE    /    PAUSED\n\nF   Enter or exit     V   View     X   Excavate\nAir   W/S   Pitch     A/D   Roll     Q/E   Yaw\nShift   Thrust     Space   Stop spin\nRelease and tap W to dip the nose\nB   Build on foot    G   Recovery    H   Hide HUD\nC   Cycle recovered enamel while driving\n\nHold Tab   Bearings     N   Day / night     M   Reduced motion    "+(reduced?"ON":"OFF")+"     ESC   Resume";
                return;
            }
            var ride=s.Active;
            rig.text=build?"WORKSHOP    /    "+turn*90+"°":s.OnFoot?"DIVER   /   PACK":ride.Name.ToUpperInvariant();
            reading.text=build ? Labels[block] : s.OnFoot ? Mathf.RoundToInt(s.Fuel*100)+"%" :
                Mathf.RoundToInt(ride.Body.Velocity.magnitude*3.6f)+" km/h";
            string reserve="";
            if (s.Driver && ride.Motion.HasThrust)
            {
                reserve="    /    "+(ride.Motion.Mixed?"Lift ":"")+Mathf.RoundToInt(ride.Motion.Boost*100)+"%";
                if (ride.Motion.Mixed) reserve+="    Jet "+Mathf.RoundToInt(ride.Motion.JetCharge*100)+"%";
            }
            fuel.text=build ? (at.Issue=="" ? "Ready" : at.Issue) : s.OnFoot ?
                (s.Flying?"Thrust":s.OnDeck?"On deck":s.DiverGrounded?"On foot":"Airborne") :
                (!s.Driver?"Passenger":(ride.Motion.Grounded?"Drive":"Airborne")+reserve);
            string prompt=build?"Scroll   Part     Q   Rotate     Left   Fit     Right   Pull     E   Repair" :
                s.OnFoot && s.FindSeat(look,out var target,out var seat) ? "F    "+target.Name+"    /    "+
                    (GarageDesigns.Saddle(seat)?"Saddle":GarageDesigns.Driver(seat)?"Drive":"Passenger"):
                s.Driver && ride.Motion.AirTime>.18f ? "W/S · Pitch    /    A/D · Roll    /    Q/E · Yaw    /    Space · Stop spin" :
                s.NearbyFind!=0 ? (!s.OnFoot ? "Striped locker   /   Explore on foot" :
                    s.Exposed ? "Move closer to recover enamel" : "X   Cut open the striped locker") :
                s.Driver && s.Tick<640 ? (ride.Motion.HasThrust?"Shift · Boost    /    ":"")+"Space · Brake    /    F · Exit    /    G · Recovery" :
                s.OnFoot && s.Tick<640 ? "Space · Jump / hold for jets    /    F · Seat    /    Esc · Controls" : "";
            keys.text=prompt;
            keys.style.display=prompt=="" ? DisplayStyle.None : DisplayStyle.Flex;
            string message=s.Message;
            if (bearings)
            {
                message=Bearing("Belfry",Belfry.Spawn-s.Diver.Position,look.direction);
                if (s.OnFoot && s.Last!=null)
                    message+="    /    "+Bearing(s.Last.Name,s.Last.Body.Position-s.Diver.Position,look.direction);
            }
            notice.text=message;
            notice.EnableInClassList("live",message.Length>0);
            aim.style.display=build||s.OnFoot ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace Game.App.Drywake
{
    internal sealed class PilotHud
    {
        readonly Label rig, reading, fuel, notice, keys, menu, aim;
        readonly VisualElement root;
        internal string OnFootHint="1–8   Market stalls     L   Lake     F   Seat     Tab   Bearings     Esc   Controls";
        bool hidden;
        MotorPool selected;
        uint boarded, revision;
        bool hasJumpJet;
        [Game.Core.StaticStateOk("Fixed lookup, populated only at type initialization")]
        internal static readonly int[] Types={0,9,1,2,3,4,5,10,11,12,13,14,6,15,16,25,7,23,8,GarageDesigns.JumpJet,18,22,24,
            GarageDesigns.Tempest,GarageDesigns.Echo,GarageDesigns.Rift,GarageDesigns.Trim,GarageDesigns.Screw};
        [Game.Core.StaticStateOk("Fixed lookup, populated only at type initialization")]
        static readonly string[] Labels={"Cast key","Frame joint","Brick","Slab","Batter","Pier","Plate","Tie",
            "Girder","Gusset","Tower","Grating","All-terrain","Flotation","Blade","Bogie","Cab seat","Saddle",
            "Thruster","Jump jet","Sprint jet","Locker","Lift pad","Tempest turret","Echo turret","Rift · Convergence","Trim tank","Marine screw"};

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

        string ThrustHint(bool airborne)
        {
            if (!selected.Motion.HasThrust) return "";
            if (selected.Motion.Mixed) return airborne ? "Shift · Tap for lift, hold for jet" : "Shift · Lift    /    W + Shift · Jet";
            if (hasJumpJet) return "Tap Shift · Lift";
            return airborne ? "Shift · Thrust" : "W + Shift · Thrust";
        }

        internal void Present(Valley world, Ray look, bool build,int block,int turn,Placement at,
            bool paused,bool recovery,bool confirm,bool reduced,bool bearings=false)
        {
            var s=world.Sim;
            var ride=s.Active;
            if (selected!=ride || (ride!=null && revision!=ride.Revision))
            {
                selected=ride;
                boarded=s.Tick;
                revision=ride?.Revision??0;
                hasJumpJet=ride!=null && ride.Parts.Exists(p=>p.Type==GarageDesigns.JumpJet && p.Health>0);
            }
            root.visible=!hidden || paused;
            if (!root.visible) return;
            string brake=s.Driver && ride.Design!=GarageDesigns.Needle && ride.Design!=GarageDesigns.Vandal ? "Handbrake" : "Brake";
            menu.style.display=paused ? DisplayStyle.Flex : DisplayStyle.None;
            if (paused)
            {
                string title=(s.Active??s.Last)?.Name??"Diver";
                string controls=s.OnFoot ? "WASD   Move     F   Board / Exit\nSpace   Jump     Hold Space   Pack thrust\nB   Build     Scroll   Part     Q   Rotate\n1–8   Market stalls on foot     R   Walk home" :
                    !s.Driver ? "Passenger" :
                    "W/S   Drive and brake     A/D   Steer\nSpace   "+brake+"     "+ThrustHint(false)+
                    "\nAir   W/S   Pitch     A/D   Roll     Q/E   Yaw\nSpace   Slow spin     "+ThrustHint(true)+
                    "\nRelease and tap W to dip the nose\nC   Cycle recovered enamel\nLeft click   Fire     Scroll   Mount     T   Call or recall wardens";
                controls+="\nL   Lake slipway     Swim   Space / C     Dive rig   E / Q     Shift   Jet";
                menu.text=confirm ? "RESET PLAYGROUND\n\nResets all edits, damage, finds and paint.\n\nENTER   Reset everything     ESC   Cancel" :
                    recovery ? "RECOVERY    /    "+title+"\n\n1   Right nearby    2   Return ride to bay\n3   Repair build here    4   Walk home\n\n5   Reset whole playground…     ESC   Back" :
                    "DRYWAKE    /    PAUSED\n\nF   Enter or exit     V   View     "+(build?"E   Patch part":"X   Excavate")+"\n"+controls+
                    "\nG   Recovery     H   Hide HUD     Hold Tab   Bearings\n\nN   Day / night     M   Reduced motion    "+(reduced?"ON":"OFF")+"     ESC   Resume";
                return;
            }
            rig.text=build?"WORKSHOP    /    "+(at.Next?.Turn??turn)*90+"°":s.OnFoot?"DIVER   /   PACK":ride.Name.ToUpperInvariant();
            reading.text=build ? Labels[block] : s.OnFoot ? Mathf.RoundToInt(s.Fuel*100)+"%" :
                Mathf.RoundToInt(ride.Body.Velocity.magnitude*3.6f)+" km/h";
            string reserve="";
            if (s.Driver && ride.Motion.HasThrust)
            {
                reserve="    /    "+(hasJumpJet?"Lift ":"Jet ")+Mathf.RoundToInt(ride.Motion.Boost*100)+"%";
                if (ride.Motion.Mixed) reserve+="    Jet "+Mathf.RoundToInt(ride.Motion.JetCharge*100)+"%";
            }
            fuel.text=build ? (at.Issue=="" ? "Ready" : at.Issue) : s.OnFoot ?
                (s.Flying?"Thrust":s.OnDeck?"On deck":s.DiverGrounded?"On foot":"Airborne") :
                (!s.Driver?"Passenger":(ride.Motion.Grounded?"Drive":"Airborne")+reserve);
            string prompt=build?"Scroll   Part     Q   Rotate     Left   Fit     Right   Pull     E   Patch     G   Recovery" :
                s.OnFoot && s.FindSeat(look,out var target,out var seat) ? "F    "+target.Name+"    /    "+
                    (GarageDesigns.Saddle(seat)?"Saddle":GarageDesigns.Driver(seat)?"Drive":"Passenger"):
                s.Driver && ride.Motion.AirTime>.18f ? "W/S · Pitch    A/D · Roll    Q/E · Yaw    Space · Slow spin"+
                    (ride.Motion.HasThrust?"    "+ThrustHint(true):"") :
                s.NearbyFind!=0 ? (!s.OnFoot ? "Striped locker   /   Explore on foot" :
                    s.Exposed ? "Move closer to recover enamel" : "X   Cut open the striped locker") :
                s.Driver && (s.Tick<640 || s.Tick-boarded<300) ? (ride.Motion.HasThrust?ThrustHint(false)+"    /    ":"")+
                    "Space · "+brake+"    /    F · Exit    /    G · Recovery" :
                s.OnFoot && s.Tick<640 ? "Space · Jump / hold for jets    /    F · Seat    /    Esc · Controls" : "";
            var patrol=world.Patrol;
            bool armed=s.Driver && patrol.Mount!=null;
            if (armed && ride.Motion.AirTime<.18f)
            {
                string call=patrol.Alive>0 ? "T  Recall "+patrol.Alive : "T  Call wardens";
                prompt=patrol.Status+"   /   Left  Fire    "+(patrol.Count>1 && !patrol.Busy?"Scroll  Swap    ":"")+call;
            }
            if (s.Driver && !armed && patrol.Alive>0) prompt="Mount lost   /   T  Recall";
            if (s.OnFoot && s.Tick<640 && prompt.StartsWith("Space"))
                prompt="F   Seat    /    Armed rides   Ballast · Kite · Splinter";
            if (!build && (prompt.Length==0 || s.OnFoot && prompt.StartsWith("Space")))
                prompt=world.Journeys.Hint ?? prompt;
            if(!build && (s.Swimming || ride!=null && ride.Motion.Water.Wet))
            {
                float depth=Mathf.Max(0,-s.Diver.Position.y);
                rig.text=s.Swimming?"DIVER    /    SOUNDING":ride.Name.ToUpperInvariant()+"    /    TRIM";
                reading.text=depth.ToString("0.0")+" m";
                fuel.text=s.Swimming?(s.PackFlow.sqrMagnitude>0?"Water jet":"Closed circuit"):!ride.Motion.Water.Floating(ride.Shape.Mass)?"Negative lift":
                    ride.Motion.Water.Jetting || ride.Motion.Boosting?"Water jet":
                    !ride.Motion.Water.Powered?"Screws lost":"Depth hold";
                if(!s.Swimming || !prompt.StartsWith("F "))
                    prompt=s.Swimming?"Space   Jet up     C   Dive     Shift   Jet     V   View     Tab   Bearings":
                        "Q / E   Depth     Shift   Jet     Space   Brake     F   Exit     Tab   Bearings";
            }
            else if(!build && ride?.Design==GarageDesigns.Lantern) prompt="Head past the lamps    /    Q   Dive     E   Rise     F   Exit";
            else if(!build && s.OnFoot && (prompt.Length==0 || s.Tick<640) && !prompt.StartsWith("F    "))
                prompt=OnFootHint;
            bool swallowed=Forge.Within(s.Diver.Position) && (s.Swimming || ride!=null && ride.Motion.Water.Wet);
            if(!build && swallowed)
            {
                rig.text="FORGE    /    "+s.Maw.Count+" of "+Forge.Finds;
                if(s.Swimming && s.Maw.Nearest>=0)
                    prompt="F   Take "+Forge.Label(s.Maw.Nearest)+"     /     Tab   Bearings";
                else if(s.Maw.Returning)
                    prompt="Exhale   /   Follow the blue lights out";
                else if(s.Maw.Swallowed && s.Diver.Position.z<Forge.Throat+17)
                    prompt=s.Maw.Sealed ? "Wait by the teeth for the next breath" : "The jaw is closing";
                else if(s.Driver) prompt="F   Swim for salvage     /     Tab   Bearings";
                else prompt="Tab   Find salvage     /     Return to the teeth to escape";
            }
            keys.text=prompt;
            keys.style.display=prompt=="" ? DisplayStyle.None : DisplayStyle.Flex;
            string message=s.Message;
            if (bearings)
            {
                message=Bearing("Switchyard",Switchyard.Spawn-s.Diver.Position,look.direction);
                if (s.OnFoot && s.Last!=null)
                    message+="    /    "+Bearing(s.Last.Name,s.Last.Body.Position-s.Diver.Position,look.direction);
                message+="\n"+Bearing("Crossing",Expeditions.Spur(s.Diver.Position)-s.Diver.Position,look.direction)+
                    "    /    "+Bearing("Spillway",Expeditions.Spillway-s.Diver.Position,look.direction)+
                    "\n"+Bearing("Ribs",(s.Diver.Position.x<422 && s.Diver.Position.z<280 ?
                        new Vector3(479,24,95) : Expeditions.Ribs)-s.Diver.Position,look.direction);
            }
            if(bearings)
            {
                var p=s.Diver.Position;
                if(Sounding.Near(p.x,p.z) && Sounding.Radius(p.x,p.z)<1.06f)
                {
                    bool inside=p.y< -48 && p.z>=1070 && p.z<1490 && Mathf.Abs(p.x-Sounding.Channel(p.z))<120;
                    float back=Mathf.Clamp(p.z-26,1064,1250),ahead=p.z+26;
                    var exit=inside?new Vector3(Sounding.Channel(back),-85,back):Sounding.Ramp;
                    var destination=!inside?Sounding.Mouth:p.z>1245?Sounding.Ledge:
                        new Vector3(Sounding.Channel(ahead),-90,ahead);
                    message=Bearing(inside?"Way out":"Slipway",exit-p,look.direction)+"    /    "+
                        Bearing(inside?"Sounding  ·  145 m down":"Arch  ·  84 m down",destination-p,look.direction);
                    if(swallowed)
                    {
                        var wayOut=p.z>1385 ? Forge.Spine(1376) : Forge.Face;
                        message=Bearing("Teeth",wayOut-p,look.direction);
                        int id=s.Maw.Closest(p,150);
                        if(id>=0)
                        {
                            var delta=Forge.Find(id)-p;
                            message+="    /    "+Bearing(Forge.Label(id),delta,look.direction)+
                                "    "+Mathf.Abs(delta.y).ToString("0")+" m "+(delta.y>0?"up":"down");
                        }
                        message+="\nSalvage   "+s.Maw.Count+" / "+Forge.Finds+"     ·     Pack   +"+(s.Maw.Cells*5)+"%";
                    }
                    else if(s.OnFoot) message+="\n"+Bearing("Lantern",s.Rides[GarageDesigns.Lantern].Body.Position-p,look.direction);
                }
                else message+="    /    "+Bearing("Lake",Sounding.Ramp-p,look.direction);
            }
            if (bearings && world.Journeys.Inscription!=null)
                message=world.Journeys.Inscription+"\n\n"+message;
            notice.text=message;
            notice.EnableInClassList("live",message.Length>0);
            aim.text=armed && patrol.Hit>0 ? "×" : "+";
            aim.style.display=build||s.OnFoot||armed ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace Game.App.Drywake
{
    internal sealed class PilotHud
    {
        readonly Label rig, reading, fuel, mission, range, notice, keys;
        readonly VisualElement root;
        int lastReading = -1, lastRange = -1, lastFuel = -1, lastMode = -1;

        internal PilotHud(UIDocument document)
        {
            root = document.rootVisualElement;
            rig = root.Q<Label>("rig");
            reading = root.Q<Label>("reading");
            fuel = root.Q<Label>("fuel");
            mission = root.Q<Label>("mission");
            range = root.Q<Label>("range");
            notice = root.Q<Label>("notice");
            keys = root.Q<Label>("keys");
        }

        internal void Toggle() => root.visible = !root.visible;

        internal void Present(Valley world, bool building, int block, bool paused)
        {
            var s = world.Sim;
            var body = s.OnFoot ? s.Diver : s.Car;
            var destination = s.Carrying ? world.Garage.Root.position : s.Truck.Position;
            int mode = building ? 2+block : s.OnFoot ? 1 : 0;
            if (lastMode != mode)
            {
                lastMode = mode;
                lastReading = lastFuel = -1;
                rig.text = building ? "FIT   /   25 CM" : s.OnFoot ? "DIVER   /   PACK" : "KEEL   /   4WD";
                keys.text = building
                    ? "1  Foundry     2  Trestle     LMB  Place     RMB  Pull     B  Exit build"
                    : s.OnFoot ? "WASD  Move     SPACE  Jets     F  Board / Take     B  Build     X  Cut     V  View     R  Return"
                    : "WASD  Drive     SHIFT  Boost     SPACE  Slide     F  Eject     X  Cut     V  View     G  Garage     H  HUD";
            }
            var current = building ? block : s.OnFoot ? Mathf.RoundToInt(s.Fuel*100) : Mathf.RoundToInt(Mathf.Abs(s.Speed)*3.6f);
            if (current != lastReading)
            {
                reading.text = building ? (block == 0 ? "Foundry" : "Trestle") : current + (s.OnFoot ? "%" : " km/h");
                lastReading = current;
            }
            int energy = s.OnFoot ? Mathf.RoundToInt(world.Mass) : Mathf.RoundToInt(s.Boost*100);
            if (lastFuel != energy)
            {
                fuel.text = s.OnFoot ? "KEEL   " + energy + " KG" : "BOOST   " + energy + "%";
                lastFuel = energy;
            }
            var delta = destination-body.Position;
            var relative = Quaternion.Inverse(body.Rotation)*delta;
            int bearing = Mathf.RoundToInt(Mathf.Atan2(relative.x,relative.z)*Mathf.Rad2Deg/10);
            int metres = Mathf.RoundToInt(delta.magnitude);
            int key = metres*1000 + bearing*10 + s.Pads + (s.Carrying ? 4 : 0);
            if (lastRange != key)
            {
                mission.text = s.Pads >= 3 ? "Lift set complete" : s.Carrying ? "Bring the pad home" :
                    s.OnDeck ? "Take a pad from the rear roof" : "Board the Breakwater";
                string direction = Mathf.Abs(bearing)>13 ? "BEHIND" : bearing < -1 ? "LEFT" : bearing > 1 ? "RIGHT" : "AHEAD";
                range.text = metres + " M   " + direction + "     /    " + s.Pads + " OF 3";
                lastRange = key;
            }
            string text = paused ? "PAUSED    /    ESC   Resume" : world.Notice.Length > 0 ? world.Notice : s.Message;
            if (notice.text != text)
            {
                notice.text = text;
                notice.EnableInClassList("live", text.Length > 0);
            }
        }
    }
}

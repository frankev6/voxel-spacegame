using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed class RoadWires
    {
        readonly LineRenderer[] spans = new LineRenderer[2];
        readonly Vector3 a = new Vector3(145.125f,5.375f,60.125f);
        readonly Vector3 b = new Vector3(155.625f,6.375f,54.125f);

        internal RoadWires(Transform parent,Material surface)
        {
            for (int i=0;i<spans.Length;i++)
            {
                var line = spans[i] = new GameObject("East gate cable").AddComponent<LineRenderer>();
                line.transform.SetParent(parent,false);
                line.sharedMaterial = surface;
                line.generateLightingData = true;
                line.startWidth = line.endWidth = .048f;
                line.startColor = line.endColor = new Color32(35,32,44,7);
                line.positionCount = 25;
                var offset = Offset(i);
                for (int j=0;j<25;j++)
                {
                    float t = j/24f;
                    line.SetPosition(j,Vector3.Lerp(a,b,t)+offset-Vector3.up*((4.3f+i)*t*(1-t)));
                }
            }
        }

        static Vector3 Offset(int i) => Vector3.right*(i==0?-.75f:.75f);
        internal void Follow(Badlands world)
        {
            int lamps=0;
            for (int i=0;i<12;i++)
                if (world.Solid(new Vector3(i%2==0?154.125f:176.125f,1.875f,12.125f+i*4))) lamps|=1<<i;
            Shader.SetGlobalInteger("_RoadLamps",lamps);
            for (int i=0;i<spans.Length;i++)
            {
                var offset = Offset(i);
                spans[i].enabled = world.Solid(a+offset) && world.Solid(b+offset);
            }
        }
    }
}

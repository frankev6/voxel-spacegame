using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §5.4. The decorative skin is supported by actual knots in the voxel structure.</summary>
    internal sealed class CableWorks : IDisposable
    {
        readonly LineRenderer[] lines = new LineRenderer[4];
        readonly Material[] materials = new Material[2];
        static readonly Vector3 Mast = new Vector3(-9.75f,7.86f,17.25f);
        internal CableWorks(Transform root,Material surface)
        {
            // A vertex-coloured tube keeps the cable readable from above the servicing deck.
            for (int i = 0; i < materials.Length; ++i) materials[i] = new Material(surface);
            for (int i = 0; i < lines.Length; ++i)
            {
                var go = new GameObject(i < 3 ? "Tension line" : "Wind vane");
                go.transform.SetParent(root,false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = materials[i == 3 ? 1 : 0];
                line.positionCount = 25;
                line.generateLightingData = true;
                line.startWidth = i == 3 ? .89f : .066f;
                line.endWidth = i == 3 ? .38f : .066f;
                line.startColor = line.endColor = new Color32(49,43,39,0);
                if (i == 3)
                {
                    var ribbon = new Gradient();
                    var keys = new GradientColorKey[8];
                    for (int j = 0; j < 8; ++j)
                        keys[j] = new GradientColorKey(j%2 == 0 ? new Color(.94f,.26f,.08f) : new Color(.96f,.87f,.67f),j/8f);
                    ribbon.mode = GradientMode.Fixed;
                    ribbon.SetKeys(keys,new[] { new GradientAlphaKey(0,0),new GradientAlphaKey(0,1) });
                    line.colorGradient = ribbon;
                }
                lines[i] = line;
            }
        }

        internal void Update(Badlands world,float seconds)
        {
            var wind = world.Wind(Mast+Vector3.forward,seconds);
            for (int i = 0; i < lines.Length; ++i)
            {
                var line = lines[i];
                bool vane = i == 3;
                var left = i == 2 ? new Vector3(-23.8f,10.4f,17) : new Vector3(-18,18.5f,11.6f+i*.8f);
                var right = new Vector3(-left.x,left.y,left.z);
                line.enabled = vane ? world.Solid(Mast) : world.Solid(left) && world.Solid(right);
                if (!line.enabled) continue;
                for (int k = 0; k <= 24; ++k)
                {
                    float t = k/24f;
                    float pulse = Sin(seconds*5.5f-t*9+i);
                    if (vane)
                    {
                        var p = Mast+wind.normalized*(t*4);
                        p.y += (.21f*pulse-.12f-.84f/(.5f+wind.magnitude))*t;
                        p.z += .19f*t*Cos(seconds*4-6*t);
                        line.SetPosition(k,p);
                    }
                    else
                    {
                        var bow = new Vector3(0,-(i == 2 ? 1.65f : 4.3f+.5f*i),wind.z*.1f+.14f*pulse);
                        line.SetPosition(k,Vector3.Lerp(left,right,t)+bow*(4*t*(1-t)));
                    }
                }
            }
        }

        public void Dispose()
        {
            foreach (var line in lines) if (line) UnityEngine.Object.Destroy(line.gameObject);
            foreach (var material in materials) if (material) UnityEngine.Object.Destroy(material);
        }
    }
}

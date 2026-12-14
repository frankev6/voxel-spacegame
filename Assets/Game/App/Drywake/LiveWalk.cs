#if UNITY_EDITOR || DRYWAKE_WALK
using System;
using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    // A local authoring session. The launcher publishes numbered DWM1 files by rename.
    // Only the visual and its simple footprint change on save. Never restart the valley.
    internal sealed class LiveWalk : IDisposable
    {
        sealed class Slot
        {
            internal string Name, Path;
            internal int Preset;
            internal long Stamp;
            internal MarketWalk Stop;
            internal GameObject Root;
            internal MolterRig Molter;
            internal Bounds Box;
        }

        readonly Transform parent;
        readonly Material surface;
        readonly Valley valley;
        readonly string events, quit, shots;
        readonly Slot[] slots;
        internal string Shortcuts => (slots.Length==1?"1":"1–"+slots.Length)+"   Preview";
        int presetMask, revision, loadedFrame;
        string pending;
        double nextCheck;

        internal LiveWalk(string folder,Transform parent,Material surface,Valley valley)
        {
            this.parent=parent;
            this.surface=surface;
            this.valley=valley;
            events=Path.Combine(folder,"frames.tsv");
            quit=Path.Combine(folder,"quit");
            if (Directory.Exists(Path.Combine(folder,"shots"))) shots=Path.Combine(folder,"shots");
            var names=File.ReadAllLines(Path.Combine(folder,"lineup.txt"));
            if (names.Length<1 || names.Length>8) throw new InvalidDataException("Expected 1–8 walk slots.");
            slots=new Slot[names.Length];
            try
            {
                for (int i=0;i<slots.Length;i++)
                {
                    var entry=names[i].Split(new[]{' '},2);
                    if (entry.Length!=2 || !int.TryParse(entry[0],out int preset) || preset<0 || preset>8)
                        throw new InvalidDataException("Invalid lineup entry.");
                    var slot=slots[i]=new Slot { Name=entry[1], Preset=preset, Path=Path.Combine(folder,(i+1)+".dwmodel") };
                    if (preset>0) presetMask|=1<<(preset-1);
                    slot.Stamp=File.GetLastWriteTimeUtc(slot.Path).Ticks;
                    Load(i);
                }
                if (presetMask!=255) Supports();
                Changed("ready\t"+slots.Length);
            }
            catch { Dispose(); throw; }
        }

        internal bool Visit(int index,ref float yaw,ref float pitch)
        {
            if (index<1 || index>slots.Length) return false;
            var stop=slots[index-1].Stop;
            if (!valley.Sim.VisitMarket(index,stop,Shortcuts)) return false;
            yaw=stop.Yaw;
            pitch=stop.Pitch;
            return true;
        }

        internal void Present(float blend)
        {
            foreach (var slot in slots) slot.Molter?.Present(valley.Sim,blend);
        }

        void Load(int i)
        {
            var slot=slots[i];
            using var input=new BinaryReader(new MemoryStream(File.ReadAllBytes(slot.Path)));
            var root=StudyReader.Read(input,slot.Name,surface);
            try
            {
                root.transform.SetParent(parent,false);
                if (slot.Preset!=0)
                {
                    if (root.transform.childCount!=1 || root.transform.GetChild(0).name!=slot.Name)
                        throw new InvalidDataException("Unexpected merchant root.");
                    slot.Stop=MarketWalk.Stop(slot.Preset);
                    root.transform.SetLocalPositionAndRotation(slot.Stop.Origin,Quaternion.Euler(0,slot.Stop.Yaw+180,0));
                    root.transform.localScale=Vector3.one*slot.Stop.Scale;
                    if (slot.Preset==4)
                    {
                        var shop=root.transform.GetChild(0);
                        slot.Molter=shop.Find("mantle/face")?new MolterRig(shop):null;
                    }
                }
                else
                {
                    // Generic studies keep authored metres. Centre the assembly, including off-axis children.
                    root.transform.localRotation=Quaternion.Euler(0,180,0);
                    var renderers=root.GetComponentsInChildren<MeshRenderer>();
                    var bounds=renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    float size=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
                    if (!float.IsFinite(size) || size<=0) throw new InvalidDataException("Empty study bounds.");
                    var stop=new MarketWalk(slot.Name,-207+32*i,-247,Mathf.Clamp(size*1.3f,5,18),
                        Mathf.Clamp(17-size*4,-18,15),suit:1);
                    var offset=stop.Origin-bounds.center+Vector3.up*bounds.extents.y;
                    root.transform.position=offset;
                    bounds.center+=offset;
                    var box=Footprint(bounds);
                    if (slot.Root && box.SqrDistance(valley.Sim.Diver.Position+Vector3.up*.8f)<.65f*.65f)
                        throw new InvalidDataException("Step clear of the new footprint and save again.");
                    slot.Stop=stop;
                    slot.Box=box;
                }
            }
            catch { StudyReader.Release(root); throw; }
            StudyReader.Release(slot.Root);
            slot.Root=root;
        }

        static Bounds Footprint(Bounds b)
        {
            // Bound occupancy even for a building. This is a scale check, not interior collision.
            var size=new Vector3(Mathf.Clamp(b.size.x,.25f,24),Mathf.Clamp(b.size.y,.25f,12),
                Mathf.Clamp(b.size.z,.25f,24));
            return new Bounds(new Vector3(b.center.x,b.min.y+size.y*.5f,b.center.z),size);
        }

        void Supports()
        {
            var bank=new VoxelBank(null,null,4);
            MarketWalk.BlockOut(bank,presetMask);
            foreach (var slot in slots)
                if (slot.Preset==0)
                {
                    var a=slot.Box.min;
                    var b=slot.Box.max;
                    bank.Box(a.x,a.y,a.z,b.x,b.y,b.z);
                }
            valley.Rocks.ReplaceStalls(bank);
        }

        void Changed(string message)
        {
            pending=message+"\n";
            loadedFrame=Time.frameCount;
        }

        internal void Poll(float yaw,float pitch)
        {
            // Report on the following update so timings include presentation of the replacement.
            if (pending!=null && Time.frameCount>loadedFrame)
            {
                var at=valley.Sim.Diver.Position;
                File.AppendAllText(events,$"{Time.frameCount}\t{at:F3}\t{yaw:F2}\t{pitch:F2}\t{pending}");
                if (shots!=null) ScreenCapture.CaptureScreenshot(Path.Combine(shots,(++revision)+".png"));
                pending=null;
            }
            if (Time.realtimeSinceStartupAsDouble<nextCheck) return;
            nextCheck=Time.realtimeSinceStartupAsDouble+.1;
            if (File.Exists(quit)) { Application.Quit(); return; }
            for (int i=0;i<slots.Length;i++)
            {
                var slot=slots[i];
                long stamp=File.GetLastWriteTimeUtc(slot.Path).Ticks;
                if (slot.Stamp==stamp) continue;
                slot.Stamp=stamp;
                try
                {
                    Load(i);
                    if (slot.Preset==0) Supports();
                    Changed("loaded\t"+(i+1)+"\t"+slot.Name);
                }
                catch (Exception error) when (error is IOException || error is InvalidDataException ||
                    error is ArgumentException || error is UnauthorizedAccessException || error is OverflowException)
                {
                    Changed("rejected\t"+(i+1)+"\t"+error.Message);
                    valley.Sim.Say("Kept previous "+slot.Name+" / "+error.Message);
                }
                break;
            }
        }

        public void Dispose()
        {
            foreach (var slot in slots) StudyReader.Release(slot?.Root);
        }
    }

    internal sealed partial class Badlands
    {
        internal void ReplaceStalls(VoxelBank replacement)
        {
            stalls.Dispose();
            stalls=replacement;
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using Game.Data.Definitions;
using Game.Data.Services;
using Game.UI.Data;
using Game.UI.ViewModels;
using Game.UI.Views;
using Unity.Mathematics;

namespace Game.Presentation.Presenters
{
    /// <summary>DEV-034: who can move the player to a district. The playground binds one while it runs; with none bound the map is
    /// read-only and Teleport says why.</summary>
    public interface IDistrictTravel
    {
        /// <summary>The district the player is at, or null.</summary>
        DistrictDefinition Current { get; }
        bool CanTeleport(DistrictDefinition district, out string reason);
        /// <summary>Moves the player there now; the message is shown either way.</summary>
        bool Teleport(DistrictDefinition district, out string message);
    }

    /// <summary>DEV-034: the districts in content as nodes on the district map. Districts in a region are joined by lines (each region a
    /// spanning tree), and each region is joined to the Hollow. Selecting one fills the details; Teleport confirms, closes the map and asks
    /// the bound <see cref="IDistrictTravel"/> to move the ship.</summary>
    public sealed class DistrictMapPresenter : IDistrictMapCommands, IDisposable
    {
        public const string NoTravel = "Teleport works in the playground for now (F1, then: playground).";
        const string Neutral = "--color-faction-neutral";
        readonly DistrictMapViewModel model;
        readonly Action<ConfirmRequest, Action<int>> confirm;
        readonly Action<string> notify;
        readonly MapData data = new();
        readonly List<DistrictDefinition> districts = new();
        DistrictMapView view;
        IDistrictTravel travel;
        int current = -1;
        bool disposed;

        public DistrictMapPresenter(DistrictMapViewModel model, ContentCatalog catalog, Action<ConfirmRequest, Action<int>> confirm, Action<string> notify)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            this.confirm = confirm ?? throw new ArgumentNullException(nameof(confirm)); this.notify = notify ?? (_ => { });
            districts.AddRange(catalog.All<DistrictDefinition>());
            BuildMap();
            model.Data = data; model.DataVersion++;
            Select(-1);
        }
        public IReadOnlyList<DistrictDefinition> Districts => districts;
        public IDistrictTravel Travel => travel;

        public void Bind(DistrictMapView view)
        {
            if (disposed) throw new ObjectDisposedException(nameof(DistrictMapPresenter));
            Unbind(); this.view = view ?? throw new ArgumentNullException(nameof(view)); view.Pushed += Pushed;
        }
        public void Unbind() { if (view != null) view.Pushed -= Pushed; view = null; }
        /// <summary>The playground binds itself while it runs; null unbinds (only the travel that is bound can unbind itself).</summary>
        public void BindTravel(IDistrictTravel value) { travel = value; Refresh(); }
        public void UnbindTravel(IDistrictTravel value) { if (ReferenceEquals(travel, value)) { travel = null; Refresh(); } }

        void BuildMap()
        {
            data.Points.Clear(); data.Lines.Clear(); data.Markers.Clear(); data.Rings.Clear();
            double2 min = double.MaxValue, max = double.MinValue;
            foreach (var d in districts)
            {
                double2 pos = new double2(d.MapPosition.x, d.MapPosition.y);
                data.Points.Add(new MapPoint
                {
                    Pos = pos, Name = d.DisplayName, RadiusPx = d.IsEmpty ? 6 : 8,
                    Flags = MapPointFlags.Known | MapPointFlags.Visited | MapPointFlags.Interactable,
                    ColorToken = d.Owner != null && !string.IsNullOrEmpty(d.Owner.MapColorToken) ? d.Owner.MapColorToken : Neutral,
                });
                min = math.min(min, pos); max = math.max(max, pos);
            }
            if (districts.Count == 0) { min = -100; max = 100; }
            data.BoundsMin = min - 60; data.BoundsMax = max + 60;
            Link();
        }

        /// <summary>A spanning tree per region (Prim, shortest first), then each region's node nearest the hub region joined to it.
        /// The hub is the region of the first district that has a playground place (the Hollow).</summary>
        void Link()
        {
            var regions = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            for (int i = 0; i < districts.Count; i++)
            {
                string r = districts[i].Region ?? "";
                if (!regions.TryGetValue(r, out var list)) regions[r] = list = new List<int>();
                list.Add(i);
            }
            foreach (var list in regions.Values)
            {
                var inTree = new List<int> { list[0] };
                while (inTree.Count < list.Count)
                {
                    int bestA = -1, bestB = -1; double best = double.MaxValue;
                    foreach (int a in inTree) foreach (int b in list)
                    {
                        if (inTree.Contains(b)) continue;
                        double d = math.distancesq(data.Points[a].Pos, data.Points[b].Pos);
                        if (d < best) { best = d; bestA = a; bestB = b; }
                    }
                    inTree.Add(bestB); data.Lines.Add(new MapLine { A = bestA, B = bestB, Known = true });
                }
            }
            int hubIndex = districts.FindIndex(d => !d.IsEmpty);
            if (hubIndex < 0) return;
            var hub = regions[districts[hubIndex].Region ?? ""];
            foreach (var list in regions.Values)
            {
                if (ReferenceEquals(list, hub)) continue;
                int bestA = -1, bestB = -1; double best = double.MaxValue;
                foreach (int a in hub) foreach (int b in list)
                {
                    double d = math.distancesq(data.Points[a].Pos, data.Points[b].Pos);
                    if (d < best) { best = d; bestA = a; bestB = b; }
                }
                data.Lines.Add(new MapLine { A = bestA, B = bestB, Known = true, Gated = true });
            }
        }

        void Pushed(object args)
        {
            Refresh();
            view?.FocusMap(current >= 0 ? data.Points[current].Pos : (data.BoundsMin + data.BoundsMax) * .5);
        }

        /// <summary>Where the player is and what the selection allows, from the bound travel.</summary>
        public void Refresh()
        {
            var at = travel?.Current;
            current = at != null ? districts.IndexOf(at) : -1;
            data.Markers.Clear();
            for (int i = 0; i < data.Points.Count; i++)
            {
                var p = data.Points[i];
                p.Flags = i == current ? p.Flags | MapPointFlags.Current : p.Flags & ~MapPointFlags.Current;
                data.Points[i] = p;
            }
            if (current >= 0) data.Markers.Add(new MapMarker { Pos = data.Points[current].Pos + new double2(0, 18), Kind = MapMarkerKind.Destination, Label = "You are here" });
            model.DataVersion++;
            Select(model.SelectedIndex);
        }

        public void Select(int pointIndex)
        {
            if (pointIndex < 0 || pointIndex >= districts.Count) pointIndex = -1;
            for (int i = 0; i < data.Points.Count; i++)
            {
                var p = data.Points[i];
                p.Flags = i == pointIndex ? p.Flags | MapPointFlags.Selected : p.Flags & ~MapPointFlags.Selected;
                data.Points[i] = p;
            }
            model.SelectedIndex = pointIndex;
            if (pointIndex < 0)
            {
                model.SelectedName = "Districts"; model.SelectedRegion = districts.Count + " places you can go";
                model.SelectedFacts = ""; model.SelectedBlurb = "Select a district on the map to read about it."; model.SelectedStatus = "";
                model.CanTeleport = false; model.TeleportBlockedReason = "";
            }
            else
            {
                var d = districts[pointIndex];
                model.SelectedName = d.DisplayName; model.SelectedRegion = d.Region ?? "";
                model.SelectedFacts = Facts(d);
                model.SelectedBlurb = d.Blurb ?? "";
                model.SelectedStatus = pointIndex == current ? "You are here." : d.IsEmpty ? "Empty for now: a plain stand-in marks the spot." : "";
                string reason;
                bool can = travel != null ? travel.CanTeleport(d, out reason) : Refuse(out reason);
                model.CanTeleport = can; model.TeleportBlockedReason = can ? "" : reason;
            }
            model.DataVersion++;
        }
        static bool Refuse(out string reason) { reason = NoTravel; return false; }

        /// <summary>The four facts the map shows for a district, one per line.</summary>
        public static string Facts(DistrictDefinition d) =>
            "Type: " + DistrictText.Kind(d.Kind) + "\nBuilt on: " + DistrictText.Host(d.Host)
            + "\nHeld by: " + (d.Owner != null ? d.Owner.DisplayName : "Nobody") + "\nLifeform: " + DistrictText.Lifeform(d.Lifeform);

        public void Teleport()
        {
            int index = model.SelectedIndex;
            if (index < 0 || index >= districts.Count || !model.CanTeleport) return;
            var target = districts[index];
            confirm(new ConfirmRequest
            {
                Title = "Teleport to " + target.DisplayName + "?",
                Body = DistrictText.Kind(target.Kind) + " · " + DistrictText.Host(target.Host) + "\nYou arrive there at once.",
                CancelIndex = 1, DefaultFocusIndex = 0,
                Options = new[]
                {
                    new ConfirmOption { Label = "Teleport", ElementName = "confirm-teleport", Enabled = true, Variant = ButtonVariant.Primary },
                    new ConfirmOption { Label = "Cancel", ElementName = "confirm-teleport-cancel", Enabled = true, Variant = ButtonVariant.Secondary },
                },
            }, choice => Chosen(choice, target));
        }
        void Chosen(int choice, DistrictDefinition target)
        {
            if (disposed || choice != 0) return;
            if (travel == null) { notify(NoTravel); return; }
            if (view != null && view.IsOpen) view.Navigator.Pop(view);
            travel.Teleport(target, out string message);
            if (!string.IsNullOrEmpty(message)) notify(message);
            Refresh();
        }

        public void FocusCurrent() => view?.FocusMap(current >= 0 ? data.Points[current].Pos : (data.BoundsMin + data.BoundsMax) * .5, false);

        public void Dispose() { if (disposed) return; Unbind(); travel = null; disposed = true; }
    }
}

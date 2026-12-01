using System;
using Game.Core;
using Game.UI.Controls;
using Game.UI.Data;
using Game.UI.ViewModels;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Game.UI.Views
{
    /// <summary>DEV-034: the district map (M). Every district is a node on the map; selecting one shows who holds it, what lives there,
    /// what kind of place it is and what it is built on. Teleport asks first, then moves the ship there.</summary>
    public sealed class DistrictMapView : UIScreen
    {
        readonly DistrictMapViewModel viewModel;
        readonly IDistrictMapCommands commands;
        MapScreenInteraction interaction;
        Label selectedName, selectedRegion, selectedFacts, selectedBlurb, selectedStatus, reason;
        Button teleport;
        bool observing;
        public DistrictMapView(DistrictMapViewModel vm, IDistrictMapCommands commands)
        { viewModel = vm ?? throw new ArgumentNullException(nameof(vm)); this.commands = commands ?? throw new ArgumentNullException(nameof(commands)); }
        public override string Key => "district-map";
        public override UILayer Layer => UILayer.Screens;
        public override InputContext Context => InputContext.Menu;
        public override bool PausesSimulation => true;
        public override bool BlocksWorldPointer => true;
        public override bool HidesHud => true;
        public override bool IsRoot => false;
        public override VisualElement DefaultFocus => Canvas;
        public MapCanvas Canvas { get; private set; }
        public Button TeleportButton => teleport;
        public event Action<object> Pushed;
        protected override void OnBuild()
        {
            Root.dataSource = viewModel;
            Canvas = Q<MapCanvas>("district-map-canvas");
            Canvas.PointClicked += commands.Select;
            selectedName = Q<Label>("district-map-selected-name"); selectedRegion = Q<Label>("district-map-selected-region");
            selectedFacts = Q<Label>("district-map-selected-facts"); selectedBlurb = Q<Label>("district-map-selected-blurb");
            selectedStatus = Q<Label>("district-map-selected-status");
            teleport = Q<Button>("district-map-teleport"); teleport.clicked += commands.Teleport;
            reason = Q<Label>("district-map-teleport-blocked");
            Q<Button>("district-map-close").clicked += Close;
            Q<Button>("district-map-focus-current").clicked += commands.FocusCurrent;
            interaction = new MapScreenInteraction(Root, Key, Canvas, () => viewModel.Data, commands.FocusCurrent);
            Refresh();
        }
        public void FocusMap(double2 center, bool frameBounds = true) => interaction.Focus(center, frameBounds);
        public override void OnPush(object args)
        {
            if (!observing) { observing = true; viewModel.propertyChanged += Changed; }
            Pushed?.Invoke(args); Refresh();
        }
        public override void OnPop() { if (observing) { observing = false; viewModel.propertyChanged -= Changed; } }
        void Changed(object sender, BindablePropertyChangedEventArgs args) => Refresh();
        void Refresh()
        {
            Canvas.SetData(viewModel.Data, viewModel.DataVersion);
            selectedName.text = viewModel.SelectedName ?? ""; selectedRegion.text = viewModel.SelectedRegion ?? "";
            selectedFacts.text = viewModel.SelectedFacts ?? ""; selectedBlurb.text = viewModel.SelectedBlurb ?? "";
            selectedStatus.text = viewModel.SelectedStatus ?? "";
            bool selected = viewModel.SelectedIndex >= 0;
            teleport.EnableInClassList(UIStyleClasses.IsHidden, !selected);
            teleport.SetEnabled(viewModel.CanTeleport);
            reason.text = selected ? viewModel.TeleportBlockedReason ?? "" : "";
            reason.EnableInClassList(UIStyleClasses.IsHidden, string.IsNullOrEmpty(reason.text));
            teleport.tooltip = viewModel.TeleportBlockedReason ?? "";
        }
    }
}

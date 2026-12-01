using System;
using Game.App.Flow;
using Game.Core;
using Game.Core.Events;
using Game.Core.Flow;
using Game.Persistence.Services;
using Game.UI.Services;
using Game.UI.ViewModels;
using Game.UI.Views;

namespace Game.App.Presenters
{
    /// <summary>App-lifetime view-model identity and screen/presenter ownership (SPEC-61 §6).</summary>
    public sealed class UiComposition : IRootScreenSet, IDisposable
    {
        readonly UIRoot ui;
        readonly SceneFlow flow;
        readonly LoadingPresenter loadingPresenter;
        readonly SaveSlotsPresenter saveSlotsPresenter;
        readonly SettingsPresenter settingsPresenter;
        readonly FleetPresenter fleetPresenter;
        readonly DockPresenter dockPresenter;
        readonly Game.Presentation.Presenters.InventoryPresenter inventoryPresenter;
        readonly Game.Presentation.Presenters.MerchantPresenter merchantPresenter;
        Game.Presentation.Presenters.HudNotificationPresenter hudNotifications;
        Game.Presentation.Presenters.HudObjectivePresenter hudObjective;
        Game.Presentation.Presenters.ScreenHotkeyRouter screenHotkeys;
        Game.Presentation.Presenters.GalaxyMapPresenter galaxyMapPresenter;
        Game.Presentation.Presenters.StarSystemMapPresenter systemMapPresenter;
        readonly Game.Presentation.Presenters.DistrictMapPresenter districtMapPresenter;
        MainMenuPresenter menuPresenter;
        PausePresenter pausePresenter;
        bool rootsBound, disposed;
        internal Game.Presentation.Bridges.DialogPresenter DialogPresenter { get; private set; }
        internal MainMenuViewModel MainMenuModel { get; } = new MainMenuViewModel();
        internal SaveSlotsViewModel SaveSlotsModel { get; } = new SaveSlotsViewModel();
        internal SettingsViewModel SettingsModel { get; } = new SettingsViewModel();
        internal PauseViewModel PauseModel { get; } = new PauseViewModel();
        internal HudViewModel HudModel { get; } = new HudViewModel();
        internal InventoryViewModel InventoryModel { get; } = new InventoryViewModel();
        internal MerchantViewModel MerchantModel { get; } = new MerchantViewModel();
        internal DialogViewModel DialogModel { get; } = new DialogViewModel();
        internal ShipLogViewModel ShipLogModel { get; } = new ShipLogViewModel();
        Game.Presentation.Presenters.ShipLogPresenter shipLogPresenter;
        Func<ContentId, bool> rumorMapNavigation;
        internal GalaxyMapViewModel GalaxyMapModel { get; } = new GalaxyMapViewModel();
        internal StarSystemMapViewModel StarSystemMapModel { get; } = new StarSystemMapViewModel();
        internal DistrictMapViewModel DistrictMapModel { get; } = new DistrictMapViewModel();
        internal FleetViewModel FleetModel { get; } = new FleetViewModel();
        internal ShipEditorViewModel ShipEditorModel { get; private set; } = new ShipEditorViewModel();
        internal DockViewModel DockModel { get; } = new DockViewModel();
        internal LoadingViewModel LoadingModel { get; } = new LoadingViewModel();

        public UiComposition(UIRoot ui)
        {
            this.ui = ui ?? throw new ArgumentNullException(nameof(ui));
            flow = Game.Core.Services.Get<SceneFlow>();
            loadingPresenter = new LoadingPresenter(flow, LoadingModel);
            Loading = new LoadingView(LoadingModel);
            ui.Register(Loading);
            loadingPresenter.Bind();
            saveSlotsPresenter = new SaveSlotsPresenter(ui, SaveSlotsModel, Game.Core.Services.Get<SaveService>(), Game.Core.Services.Get<IGameFlow>());
            ui.Register(new SaveSlotsView(SaveSlotsModel, saveSlotsPresenter));
            saveSlotsPresenter.Bind();
            settingsPresenter = new SettingsPresenter(ui, SettingsModel,
                Game.Core.Services.Get<Game.App.Settings.SettingsService>(), Game.Core.Services.Get<Game.Input.InputService>());
            ui.Register(new SettingsView(SettingsModel, settingsPresenter));
            settingsPresenter.Bind();
            pausePresenter = new PausePresenter(ui, PauseModel, Game.Core.Services.Get<IGameFlow>(), ShowSaveSlots, ShowSettings);
            ui.Register(new PauseView(PauseModel, pausePresenter));
            pausePresenter.Bind();
            var economy = Game.Core.Services.Get<Game.Economy.EconomyService>();
            inventoryPresenter = new Game.Presentation.Presenters.InventoryPresenter(InventoryModel);
            inventoryPresenter.Bind(economy.Inventory, economy.Wallet);
            ui.Register(new InventoryView(InventoryModel, inventoryPresenter));
            merchantPresenter = new Game.Presentation.Presenters.MerchantPresenter(ui, MerchantModel, economy.Inventory, economy.Wallet);
            ui.Register(new MerchantView(MerchantModel, merchantPresenter));
            merchantPresenter.Bind();
            Game.Core.Services.Register(merchantPresenter);
            var session = Game.Core.Services.Get<Game.App.Session.GameSession>();
            var docking = Game.Core.Services.Get<Game.Galaxy.Services.DockingService>();
            fleetPresenter = new FleetPresenter(FleetModel, Game.Core.Services.Get<Game.Data.Services.ContentService>().Catalog);
            fleetPresenter.Bind(session.Fleet, docking);
            ui.Register(new FleetView(FleetModel, fleetPresenter));
            dockPresenter = new DockPresenter(ui, DockModel, docking, Game.Core.Services.Get<Game.Galaxy.Services.GalaxyService>(),
                Game.Core.Services.Get<Game.App.Economy.MerchantDirectory>(), Game.Core.Services.Get<IGameFlow>());
            ui.Register(new DockView(DockModel, dockPresenter));
            Game.Core.Services.Register(dockPresenter); dockPresenter.Bind();
            // DEV-034: the district map (M); the playground binds the teleport while it runs
            districtMapPresenter = new Game.Presentation.Presenters.DistrictMapPresenter(DistrictMapModel, Game.Core.Services.Get<Game.Data.Services.ContentService>().Catalog,
                ui.Confirm.Show, text => ui.Notifications.Post(new Game.UI.Data.Notification { Kind = Game.UI.Data.NotificationKind.Info, Label = text }));
            var districtView = new DistrictMapView(DistrictMapModel, districtMapPresenter); ui.Register(districtView); districtMapPresenter.Bind(districtView);
            Game.Core.Services.Register(districtMapPresenter);
            EventBus<SessionReset>.Subscribe(OnSessionReset);
        }
        public UIScreen MainMenu => ui.Navigator.Get<MainMenuView>();
        public UIScreen FlightHud => ui.Navigator.Get<FlightHudView>();
        public UIScreen ShipEditor => ui.Navigator.Get<ShipEditorView>();
        public UIScreen Loading { get; }

        internal void BindEditorLauncher(Game.App.EditorHost.ShipEditorLauncher launcher) => fleetPresenter.BindLauncher(launcher);

        internal void BindDockLaunchers(Game.App.Economy.MerchantLauncher merchants, Game.App.EditorHost.ShipEditorLauncher editor)
            => dockPresenter.BindLaunchers(merchants, editor);

        internal void ShowFleet() { fleetPresenter.Refresh(); ui.Navigator.Push<FleetView>(); }

        internal void ShowInventory() => ui.Navigator.Push<InventoryView>();

        internal void BindMapPresenters(Unity.Entities.World world)
        {
            CheckAlive();
            if (galaxyMapPresenter != null) throw new InvalidOperationException("Map presenters are already installed.");
            var galaxy = Game.Core.Services.Get<Game.Galaxy.Services.GalaxyService>();
            var query = Game.Core.Services.Get<Game.Narrative.ShipLog.ShipLogQuery>();
            galaxyMapPresenter = new Game.Presentation.Presenters.GalaxyMapPresenter(GalaxyMapModel, galaxy,
                Game.Core.Services.Get<Game.Galaxy.Services.GalaxyMapModel>(), Game.Core.Services.Get<Game.Galaxy.Services.TravelService>());
            var galaxyView = new GalaxyMapView(GalaxyMapModel, galaxyMapPresenter); ui.Register(galaxyView); galaxyMapPresenter.Bind(galaxyView, query);
            systemMapPresenter = new Game.Presentation.Presenters.StarSystemMapPresenter(StarSystemMapModel, galaxy,
                Game.Core.Services.Get<Game.Galaxy.Services.StarSystemLoader>(), world);
            var systemView = new StarSystemMapView(StarSystemMapModel, systemMapPresenter); ui.Register(systemView); systemMapPresenter.Bind(systemView, query);
            Game.Core.Services.Register(galaxyMapPresenter); Game.Core.Services.Register(systemMapPresenter);
        }

        // HUD-014's rumor route calls this with the canonical authored target ID.
        internal bool ShowGalaxyMapSelected(Game.Galaxy.Data.StarSystemId starSystemId)
        {
            CheckAlive();
            if (galaxyMapPresenter == null || !starSystemId.IsValid) return false;
            var galaxy = Game.Core.Services.Get<Game.Galaxy.Services.GalaxyService>();
            if (galaxy.Galaxy == null || !galaxy.Galaxy.TryGetIndex(starSystemId, out _)) return false;
            bool shown = galaxy.State.IsKnown(starSystemId);
            if (!shown)
                foreach (var marker in Game.Core.Services.Get<Game.Narrative.ShipLog.ShipLogQuery>().Markers)
                    if (marker.Kind == Game.Narrative.ShipLog.NarrativeMarkerKind.Rumor && !marker.StarSystem.IsNone &&
                        Game.Galaxy.Data.StarSystemId.FromAuthored(marker.StarSystem.Hash).Equals(starSystemId)) { shown = true; break; }
            if (!shown) return false;
            var view = ui.Navigator.Get<GalaxyMapView>();
            if (view.IsOpen) ui.Navigator.Pop(view);
            ui.Navigator.Push(view, starSystemId);
            return view.IsOpen;
        }

        internal void ShowSettings() => settingsPresenter.Show();
        // HUD redesign: while the flight HUD is on top, toasts rise from the player's ship (NotificationService.SetAnchor).
        void AnchorToasts(object sender, UnityEngine.UIElements.BindablePropertyChangedEventArgs args)
        {
            if (!ReferenceEquals(args.propertyName, nameof(HudViewModel.MarksVersion))) return;
            bool atShip = HudModel.HasShip && HudModel.ShowShip && ui.Navigator.Top is FlightHudView;
            ui.Notifications.SetAnchor(atShip, HudModel.ShipPoint);
        }

        internal void BindHudPresenters(Game.Input.InputService input, Game.Data.Services.ContentCatalog content)
        {
            CheckAlive();
            if (!rootsBound) throw new InvalidOperationException("Install scene roots before HUD presenters.");
            if (screenHotkeys != null) throw new InvalidOperationException("HUD presenters are already installed.");
            hudNotifications = new Game.Presentation.Presenters.HudNotificationPresenter(ui.Notifications, content);
            hudObjective = new Game.Presentation.Presenters.HudObjectivePresenter(HudModel);
            screenHotkeys = new Game.Presentation.Presenters.ScreenHotkeyRouter(ui.Navigator, input, ResolveHotkeyScreen,
                text => ui.Notifications.Post(new Game.UI.Data.Notification { Kind = Game.UI.Data.NotificationKind.Info, Label = text }));
            hudNotifications.Bind(); screenHotkeys.Bind();
            HudModel.propertyChanged += AnchorToasts;
            RebindHudObjective();
        }
        // QST-008 calls this if its canonical query is registered after BindHudPresenters.
        internal bool BindHudObjectiveQuery(Game.Narrative.ShipLog.ShipLogQuery query)
        {
            CheckAlive();
            if (hudObjective == null) throw new InvalidOperationException("Install HUD presenters before binding their query.");
            return hudObjective.Bind(query);
        }
        void RebindHudObjective()
        {
            if (hudObjective == null) return;
            hudObjective.Unbind();
            if (Game.Core.Services.TryGet<Game.Narrative.ShipLog.ShipLogQuery>(out var query)) hudObjective.Bind(query);
        }
        UIScreen ResolveHotkeyScreen(string key)
        {
            UIScreen screen;
            // Get is the existing canonical registration API. Pending feature views stay unavailable.
            try
            {
                switch (key)
                {
                    case "inventory": screen = ui.Navigator.Get<InventoryView>(); break;
                    case "fleet": screen = ui.Navigator.Get<FleetView>(); break;
                    case "ship-log": screen = ui.Navigator.Get<ShipLogView>(); break;
                    case "galaxy-map": screen = ui.Navigator.Get<GalaxyMapView>(); break;
                    case "system-map": screen = ui.Navigator.Get<StarSystemMapView>(); break;
                    case "district-map": screen = ui.Navigator.Get<DistrictMapView>(); break;
                    default: return null;
                }
            }
            catch (InvalidOperationException) { return null; }
            if (screen is FleetView) fleetPresenter.Refresh();
            return screen;
        }

        internal void BindDialog(Game.Narrative.Dialog.DialogService service, Game.Data.Services.ContentCatalog content, IUISoundSink sound)
        {
            CheckAlive();
            if (DialogPresenter != null) throw new InvalidOperationException("Dialog presenter is already installed.");
            DialogPresenter = new Game.Presentation.Bridges.DialogPresenter(service, content, DialogModel, ui.Navigator, sound);
        }

        // QST-008 installs this once the canonical query exists; no shell view or substitute query is registered.
        internal void BindShipLogQuery(Game.Narrative.ShipLog.ShipLogQuery query)
        {
            CheckAlive();
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (shipLogPresenter == null)
            {
                shipLogPresenter = new Game.Presentation.Presenters.ShipLogPresenter(ShipLogModel,
                    Game.Core.Services.Get<Game.Data.Services.ContentService>().Catalog,
                    system => rumorMapNavigation != null && rumorMapNavigation(system),
                    text => ui.Notifications.Post(new Game.UI.Data.Notification { Kind = Game.UI.Data.NotificationKind.Info, Label = text }));
                shipLogPresenter.Bind(query); ui.Register(new ShipLogView(ShipLogModel, shipLogPresenter));
            }
            else shipLogPresenter.Bind(query);
        }
        internal void BindShipLogMapNavigation(Func<ContentId, bool> navigate)
        { CheckAlive(); rumorMapNavigation = navigate ?? throw new ArgumentNullException(nameof(navigate)); }

        internal void ShowSaveSlots(SaveSlotsMode mode) => saveSlotsPresenter.Show(mode);

        // Installed only with real screen/launcher navigation, never placeholder command implementations.
        internal void BindMenuNavigation(Action<SaveSlotsMode> showSlots, Action openLab, Action showSettings)
        {
            CheckAlive();
            if (menuPresenter != null) throw new InvalidOperationException("Menu navigation is already installed.");
            if (showSlots == null) throw new ArgumentNullException(nameof(showSlots));
            var session = Game.Core.Services.Get<IGameFlow>();
            var saves = Game.Core.Services.Get<SaveService>();
            var menu = new MainMenuPresenter(ui, MainMenuModel, session, saves,
                () => showSlots(SaveSlotsMode.Load), openLab, showSettings);
            ui.Register(new MainMenuView(MainMenuModel, menu));
            menuPresenter = menu;
            menu.Bind();
        }
        internal void BindSceneRoots(Func<string, string> bindingDisplay, Game.App.EditorHost.EditorHostServices editorServices)
        {
            CheckAlive();
            if (rootsBound) throw new InvalidOperationException("Scene roots are already installed.");
            if (menuPresenter == null) throw new InvalidOperationException("Install menu navigation before scene roots.");
            if (bindingDisplay == null) throw new ArgumentNullException(nameof(bindingDisplay));
            if (editorServices == null) throw new ArgumentNullException(nameof(editorServices));
            ui.Register(new FlightHudView(HudModel, bindingDisplay));
            ShipEditorModel = editorServices.Model; // ADR-0097: already registered by the persistent editor owner.
            flow.SetRootScreens(this);
            rootsBound = true;
        }
        void OnSessionReset(SessionReset value)
        {
            if (disposed) return;
            // Never replace view models: views and bindings retain these exact objects across sessions.
            menuPresenter?.Unbind();
            pausePresenter?.Unbind();
            menuPresenter?.Bind();
            pausePresenter?.Bind();
            saveSlotsPresenter.ResetSession();
            settingsPresenter.Unbind();
            settingsPresenter.Bind();
            loadingPresenter.Dispose();
            loadingPresenter.Bind();
            var economy = Game.Core.Services.Get<Game.Economy.EconomyService>();
            inventoryPresenter.Bind(economy.Inventory, economy.Wallet);
            merchantPresenter.ResetSession();
            fleetPresenter.Bind(Game.Core.Services.Get<Game.App.Session.GameSession>().Fleet, Game.Core.Services.Get<Game.Galaxy.Services.DockingService>());
            hudObjective?.Unbind();
            if (value.Reason != SessionResetReason.Cleared) RebindHudObjective();
            galaxyMapPresenter?.Reset(); systemMapPresenter?.Reset();
            if (shipLogPresenter != null)
            {
                shipLogPresenter.Unbind();
                if (value.Reason != SessionResetReason.Cleared && Game.Core.Services.TryGet<Game.Narrative.ShipLog.ShipLogQuery>(out var query)) shipLogPresenter.Bind(query);
            }
            // TODO(HUD-009): rebind the HUD sync's remaining production bindings to the new session here.
        }
        internal void Tick()
        {
            if (disposed) return;
            menuPresenter?.Tick();
            pausePresenter?.Tick();
            loadingPresenter.Tick();
            saveSlotsPresenter.Tick();
            galaxyMapPresenter?.Tick(); systemMapPresenter?.Tick();
        }
        void CheckAlive() { if (disposed) throw new ObjectDisposedException(nameof(UiComposition)); }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            EventBus<SessionReset>.Unsubscribe(OnSessionReset);
            HudModel.propertyChanged -= AnchorToasts; screenHotkeys?.Dispose(); hudNotifications?.Dispose(); hudObjective?.Dispose();
            if (galaxyMapPresenter != null) { Game.Core.Services.Unregister(galaxyMapPresenter); galaxyMapPresenter.Dispose(); }
            if (systemMapPresenter != null) { Game.Core.Services.Unregister(systemMapPresenter); systemMapPresenter.Dispose(); }
            shipLogPresenter?.Dispose(); rumorMapNavigation = null;
            DialogPresenter?.Dispose();
            Game.Core.Services.Unregister(dockPresenter); dockPresenter.Dispose();
            Game.Core.Services.Unregister(districtMapPresenter); districtMapPresenter.Dispose();
            loadingPresenter.Dispose();
            saveSlotsPresenter.Dispose();
            settingsPresenter.Dispose();
            inventoryPresenter.Dispose();
            fleetPresenter.Dispose();
            Game.Core.Services.Unregister(merchantPresenter);
            merchantPresenter.Dispose();
            pausePresenter?.Dispose();
            menuPresenter?.Dispose();
            if (rootsBound) flow.SetRootScreens(null);
        }
        // Remaining downstream screens retain their own implementation tasks.
    }
}
